using System.Text.Json;
using Loris.Automations;
using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;
using Loris.Data;
using Loris.Events;
using Loris.Logging;
using Loris.Messages.Event;
using Loris.Models;
using Loris.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Loris.Services;

public sealed class AutomationService(
    ILogger<AutomationService> logger,
    LorisDbContext context,
    IServiceProvider provider,
    IAutomationIndex index,
    IOptions<JsonOptions> jsonOptions
) : IAutomationService
{
    private readonly IAutomationIndex _index = index;
    private readonly IServiceProvider _provider = provider;
    private readonly LorisDbContext _ctx = context;
    private readonly ILogger<AutomationService> _logger = logger;
    private readonly JsonSerializerOptions _jsonOptions = jsonOptions.Value.JsonSerializerOptions;

    public async Task<IEnumerable<AutomationDto>> GetAppliedAsync(
        CancellationToken cancellationToken = default
    )
    {
        var automations = await _ctx.Automations.ToListAsync(cancellationToken);
        return automations.Select(a => AutomationDto.FromModel(a, _jsonOptions));
    }

    public async Task<IReadOnlyList<AutomationError>> ValidateAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    )
    {
        var validationResults = await ValidateRulesAsync(rules, cancellationToken);

        var errors = rules
            .Zip(validationResults)
            .SelectMany(pair => ExtractRuleErrors(pair.First, pair.Second))
            .ToList();

        if (errors.Count == 0)
        {
            _logger.RulesValidationCompleted(rules.Count);
        }
        return errors;
    }

    public async Task<IReadOnlyList<AutomationError>> ApplyAsync(
        IReadOnlyList<AutomationDto> rules,
        bool startup = false,
        CancellationToken cancellationToken = default
    )
    {
        var validationResults = await ValidateRulesAsync(rules, cancellationToken);
        var errors = rules
            .Zip(validationResults)
            .SelectMany(ruleAndResult =>
                ExtractRuleErrors(ruleAndResult.First, ruleAndResult.Second)
            )
            .ToList();

        // early return when it's not a startup
        // filter out errors otherwise
        if (!startup && errors.Count > 0)
        {
            return errors;
        }
        else if (errors.Count > 0)
        {
            FilterOutErrors(errors, ref rules, ref validationResults);
        }

        if (!startup)
        {
            using var transaction = await _ctx.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var deleted = await _ctx.Automations.ExecuteDeleteAsync(cancellationToken);
                await SaveAsync(rules, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                _logger.RulesReplacementSucceeded(deleted, rules.Count);
            }
            catch (Exception ex)
            {
                _logger.RulesReplacementFailed(ex);
                throw;
            }
        }

        // compile and apply rules
        var automations = Compile(rules, validationResults);
        ApplyToIndex(automations);

        _logger.AutomationsApplied(rules.Count, automations.Count);

        return [];
    }

    private static void FilterOutErrors(
        List<AutomationError> errors,
        ref IReadOnlyList<AutomationDto> rules,
        ref List<AutomationValidationResult> validationResults
    )
    {
        var invalidIdsSet = errors.Select(error => error.Id).ToHashSet();

        var filteredRules = new List<AutomationDto>(rules.Count);
        var filteredResults = new List<AutomationValidationResult>(rules.Count);

        // using errors filter out
        // invalid rules
        // validation results
        foreach (var (rule, result) in rules.Zip(validationResults))
        {
            if (invalidIdsSet.Contains(rule.Id))
            {
                continue;
            }

            filteredRules.Add(rule);
            filteredResults.Add(result);
        }

        rules = filteredRules;
        validationResults = filteredResults;
    }

    private void ApplyToIndex(List<CompiledAutomation> automations)
    {
        Dictionary<IEvent, List<CompiledAutomation>> index = [];
        foreach (var val in automations)
        {
            if (!index.TryGetValue(val.Trigger, out List<CompiledAutomation>? list))
            {
                list = [];
                index.Add(val.Trigger, list);
            }
            list.Add(val);

            _logger.TriggerIndexed(val.Name, val.Id, val.Trigger.GetType().Name);
        }
        _index.Update(index);
    }

    private List<CompiledAutomation> Compile(
        IReadOnlyList<AutomationDto> rules,
        IEnumerable<AutomationValidationResult> validationResults
    )
    {
        List<CompiledAutomation> automations = [];
        foreach (var (rule, validation) in rules.Zip(validationResults))
        {
            var triggers = rule
                .Triggers.Zip(validation.Triggers)
                .Select(pair => CompileTrigger(rule, pair.First, pair.Second.Lookup));
            var conditions = rule
                .Conditions.Zip(validation.Conditions)
                .Select(pair => CompileCondition(rule, pair.First, pair.Second.Lookup))
                .ToList();
            var actions = rule
                .Actions.Zip(validation.Actions)
                .Select(pair => CompileAction(rule, pair.First, pair.Second.Lookup))
                .ToList();

            automations.AddRange(
                triggers.Select(trigger => new CompiledAutomation(
                    rule.Id,
                    rule.Name,
                    trigger.Event,
                    trigger.Filter,
                    conditions,
                    actions
                ))
            );
        }

        return automations;
    }

    private async Task<List<AutomationValidationResult>> ValidateRulesAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken
    )
    {
        var triggersTask = ProcessRulesAsync(
            rules,
            r => r.Triggers,
            ValidateTrigger,
            cancellationToken
        );
        var conditionsTask = ProcessRulesAsync(
            rules,
            r => r.Conditions,
            ValidateCondition,
            cancellationToken
        );
        var actionsTask = ProcessRulesAsync(
            rules,
            r => r.Actions,
            ValidateAction,
            cancellationToken
        );

        await Task.WhenAll(triggersTask, conditionsTask, actionsTask);

        return Enumerable
            .Zip(await triggersTask, await conditionsTask, await actionsTask)
            .Select(v => new AutomationValidationResult(v.First, v.Second, v.Third))
            .ToList();
    }

    private List<AutomationError> ExtractRuleErrors(
        AutomationDto rule,
        AutomationValidationResult results
    )
    {
        var ruleErrors = ExtractBlockErrors("triggers", rule, rule.Triggers, results.Triggers)
            .Concat(ExtractBlockErrors("conditions", rule, rule.Conditions, results.Conditions))
            .Concat(ExtractBlockErrors("actions", rule, rule.Actions, results.Actions))
            .ToList();

        if (ruleErrors.Count > 0)
        {
            _logger.RuleValidationFailed(
                rule.Name,
                rule.Id,
                ruleErrors.Count,
                ruleErrors[0].Pointer,
                ruleErrors[0].Details
            );
        }

        return ruleErrors;
    }

    private static IEnumerable<AutomationError> ExtractBlockErrors<TBlock>(
        string sectionName,
        AutomationDto rule,
        IReadOnlyList<TBlock> blocks,
        IReadOnlyList<BlockValidationResult> results
    )
        where TBlock : IAutomationBlock
    {
        for (int i = 0; i < results.Count; i++)
        {
            var result = results[i];
            if (!result.IsFailure)
                continue;

            var ServiceKey = blocks[i].ServiceKey;
            var prefix = $"{sectionName}.[{i}].{ServiceKey}";

            foreach (var error in result.Errors)
            {
                yield return new(
                    rule.Id,
                    rule.Name,
                    $"{prefix}.{error.Field}",
                    error.Value,
                    error.Description
                );
            }
        }
    }

    private async Task SaveToDiskAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    )
    {
        // we need to use transaction, to ensure automations replacement does
        // not corrupt data on failure

        using var transaction = await _ctx.Database.BeginTransactionAsync(cancellationToken);

        int deleted = _ctx.Automations.Count();

        try
        {
            _ctx.Automations.RemoveRange(_ctx.Automations);

            var automations = new List<Automation>();
            foreach (var rule in rules)
            {
                var automation = new Automation
                {
                    Name = rule.Name,
                    AutomationId = rule.Id,
                    Triggers = JsonSerializer.Serialize(rule.Triggers, _jsonOptions),
                    Conditions = JsonSerializer.Serialize(rule.Conditions, _jsonOptions),
                    Actions = JsonSerializer.Serialize(rule.Actions, _jsonOptions),
                };
                foreach (var trigger in rule.Triggers)
                {
                    await AttachDeviceReferences(trigger, automation, cancellationToken);
                }
                foreach (var condition in rule.Conditions)
                {
                    await AttachDeviceReferences(condition, automation, cancellationToken);
                }
                foreach (var action in rule.Actions)
                {
                    await AttachDeviceReferences(action, automation, cancellationToken);
                }
            }

            _ctx.Automations.AddRange(automations);
            await _ctx.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.RulesReplacementFailed(ex);

            // throw for the sake of the request
            throw;
        }
    }

    private async Task SaveAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    )
    {
        var automations = new List<Automation>();
        foreach (var rule in rules)
        {
            var automation = new Automation
            {
                Name = rule.Name,
                AutomationId = rule.Id,
                Triggers = JsonSerializer.Serialize(rule.Triggers, _jsonOptions),
                Conditions = JsonSerializer.Serialize(rule.Conditions, _jsonOptions),
                Actions = JsonSerializer.Serialize(rule.Actions, _jsonOptions),
            };
            automations.Add(automation);
            foreach (var trigger in rule.Triggers)
            {
                await AttachDeviceReferences(trigger, automation, cancellationToken);
            }
            foreach (var condition in rule.Conditions)
            {
                await AttachDeviceReferences(condition, automation, cancellationToken);
            }
            foreach (var action in rule.Actions)
            {
                await AttachDeviceReferences(action, automation, cancellationToken);
            }
        }

        _ctx.Automations.AddRange(automations);
        await _ctx.SaveChangesAsync(cancellationToken);
    }

    private async Task AttachDeviceReferences(
        IAutomationBlock block,
        Automation automation,
        CancellationToken cancellationToken
    )
    {
        if (block is ISensorBlock sensorBlock)
        {
            var sensor =
                await sensorBlock.GetSensorAsync(_ctx, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Automation {automation.AutomationId} references sensor, but the {nameof(ISensorBlock)}.{nameof(ISensorBlock.GetSensorAsync)} returns null"
                );
            var trackedSensor = _ctx
                .ChangeTracker.Entries<Sensor>()
                .FirstOrDefault(e => e.Entity.SensorId == sensor.SensorId)
                ?.Entity;
            if (trackedSensor is not null)
            {
                automation.Sensors.Add(trackedSensor);
            }
            else
            {
                var stub = new Sensor { SensorId = sensor.SensorId };
                _ctx.Attach(stub);
                automation.Sensors.Add(stub);
            }
        }
        if (block is IFunctionBlock functionBlock)
        {
            var function =
                await functionBlock.GetFunctionAsync(_ctx, cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Automation {automation.AutomationId} references function, but the {nameof(IFunctionBlock)}.{nameof(IFunctionBlock.GetFunctionAsync)} returns null"
                );
            var trackedFunction = _ctx
                .ChangeTracker.Entries<Function>()
                .FirstOrDefault(e => e.Entity.FunctionId == function.FunctionId)
                ?.Entity;
            if (trackedFunction is not null)
            {
                automation.Functions.Add(trackedFunction);
            }
            else
            {
                var stub = new Function { FunctionId = function.FunctionId };
                _ctx.Attach(stub);
                automation.Functions.Add(stub);
            }
        }
    }

    // ========================================================================
    // COMPILING SERVICE HELPERS
    // ========================================================================

    private (IEvent Event, Func<IEventMessage, bool> Filter) CompileTrigger(
        AutomationDto rule,
        ITriggerDto dto,
        LookupContext? lookup
    )
    {
        _logger.CompilingBlock("Trigger", dto.ServiceKey, rule.Name, rule.Id);

        var service = _provider.GetKeyedService<ITriggerCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(nameof(ITriggerCompiler), dto.ServiceKey, rule.Name, rule.Id);
            throw new InvalidOperationException(
                $"No trigger compiler found for '{dto.ServiceKey}'"
            );
        }

        try
        {
            return service.Compile(dto, lookup);
        }
        catch (Exception ex)
        {
            _logger.BlockCompilationFailed(ex, "Trigger", dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    private Func<IStateCache, bool> CompileCondition(
        AutomationDto rule,
        IConditionDto dto,
        LookupContext? lookup
    )
    {
        _logger.CompilingBlock("Condition", dto.ServiceKey, rule.Name, rule.Id);

        var service = _provider.GetKeyedService<IConditionCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(
                nameof(IConditionCompiler),
                dto.ServiceKey,
                rule.Name,
                rule.Id
            );
            throw new InvalidOperationException(
                $"No condition compiler found for '{dto.ServiceKey}'"
            );
        }

        try
        {
            return service.Compile(dto, lookup);
        }
        catch (Exception ex)
        {
            _logger.BlockCompilationFailed(ex, "Condition", dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    private Func<CancellationToken, Task<Result<IActionDto>>> CompileAction(
        AutomationDto rule,
        IActionDto dto,
        LookupContext? lookup
    )
    {
        _logger.CompilingBlock("Action", dto.ServiceKey, rule.Name, rule.Id);

        var service = _provider.GetKeyedService<IActionCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(nameof(IActionCompiler), dto.ServiceKey, rule.Name, rule.Id);
            throw new InvalidOperationException($"No action compiler found for '{dto.ServiceKey}'");
        }

        try
        {
            return service.Compile(dto, lookup);
        }
        catch (Exception ex)
        {
            _logger.BlockCompilationFailed(ex, "Action", dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    // ========================================================================
    // VALIDATION SERVICE HELPERS
    // ========================================================================

    private async Task<BlockValidationResult> ValidateTrigger(
        AutomationDto rule,
        ITriggerDto dto,
        CancellationToken cancellationToken
    )
    {
        _logger.ValidatingBlock("Trigger", dto.ServiceKey, rule.Name, rule.Id);
        var service = _provider.GetKeyedService<ITriggerCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(nameof(ITriggerCompiler), dto.ServiceKey, rule.Name, rule.Id);
            throw new InvalidOperationException(
                $"No trigger compiler found for '{dto.ServiceKey}'"
            );
        }
        try
        {
            return await service.ValidateAsync(dto, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.BlockValidationThrew(ex, dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    private async Task<BlockValidationResult> ValidateCondition(
        AutomationDto rule,
        IConditionDto dto,
        CancellationToken cancellationToken
    )
    {
        _logger.ValidatingBlock("Condition", dto.ServiceKey, rule.Name, rule.Id);
        var service = _provider.GetKeyedService<IConditionCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(
                nameof(IConditionCompiler),
                dto.ServiceKey,
                rule.Name,
                rule.Id
            );
            throw new InvalidOperationException(
                $"No condition compiler found for '{dto.ServiceKey}'"
            );
        }
        try
        {
            return await service.ValidateAsync(dto, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.BlockValidationThrew(ex, dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    private async Task<BlockValidationResult> ValidateAction(
        AutomationDto rule,
        IActionDto dto,
        CancellationToken cancellationToken
    )
    {
        _logger.ValidatingBlock("Action", dto.ServiceKey, rule.Name, rule.Id);
        var service = _provider.GetKeyedService<IActionCompiler>(dto.ServiceKey);
        if (service is null)
        {
            _logger.CompilerNotFound(nameof(IActionCompiler), dto.ServiceKey, rule.Name, rule.Id);
            throw new InvalidOperationException(
                $"No condition compiler found for '{dto.ServiceKey}'"
            );
        }
        try
        {
            return await service.ValidateAsync(dto, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.BlockValidationThrew(ex, dto.ServiceKey, rule.Name, rule.Id);
            throw;
        }
    }

    private static async Task<List<List<TResult>>> ProcessRulesAsync<TItem, TResult>(
        IEnumerable<AutomationDto> rules,
        Func<AutomationDto, IEnumerable<TItem>> blockSelector,
        Func<AutomationDto, TItem, CancellationToken, Task<TResult>> process,
        CancellationToken cancellationToken
    )
    {
        var results = new List<List<TResult>>();
        foreach (var rule in rules)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var blockResults = new List<TResult>();
            foreach (var block in blockSelector(rule))
            {
                cancellationToken.ThrowIfCancellationRequested();
                blockResults.Add(await process(rule, block, cancellationToken));
            }
            results.Add(blockResults);
        }
        return results;
    }

    private sealed record AutomationValidationResult(
        IReadOnlyList<BlockValidationResult> Triggers,
        IReadOnlyList<BlockValidationResult> Conditions,
        IReadOnlyList<BlockValidationResult> Actions
    ) { }
}
