using System.Text.Json;
using Loris.Automations;
using Loris.Contracts.Automation;
using Loris.Data;
using Loris.Logging;
using Loris.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Loris.Services;

public sealed class AutomationService(
    ILogger<AutomationService> logger,
    IAutomationPipeline pipeline,
    LorisDbContext context,
    IServiceProvider provider,
    IAutomationIndex index,
    IOptions<JsonOptions> jsonOptions
) : IAutomationService
{
    private readonly IAutomationPipeline _pipeline = pipeline;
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

    public async Task<IEnumerable<AutomationLogResponse>> GetLogsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default
    ) =>
        await _ctx
            .AutomationLogs.Where(log => log.Time >= from && log.Time < to)
            .Select(log => AutomationLogResponse.FromModel(log, _jsonOptions))
            .ToListAsync(cancellationToken);

    public Task<IReadOnlyList<AutomationError>> ValidateAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    ) => _pipeline.ValidateAsync(rules, cancellationToken);

    public async Task<IReadOnlyList<AutomationError>> ApplyAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    )
    {
        var errors = await _pipeline.ApplyAsync(
            rules,
            ignoreInvalidRules: false,
            cancellationToken
        );
        if (errors.Count > 0)
        {
            return errors;
        }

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
            await _pipeline.ApplyAsync([], ignoreInvalidRules: false, CancellationToken.None);
            throw;
        }

        return [];
    }

    private async Task SaveAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    )
    {
        var automations = new List<Automation>();
        foreach (var rule in rules)
        {
            var automation = Automation.FromDto(rule, _jsonOptions);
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
}
