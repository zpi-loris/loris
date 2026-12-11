using System.Text.Json;
using Loris.Automations;
using Loris.Data;
using Loris.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Loris.Jobs;

public class PreStartupAutomationJob(
    ILogger<PreStartupAutomationJob> logger,
    IServiceScopeFactory serviceScopeFactory,
    IOptions<JsonOptions> jsonOptions
) : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory = serviceScopeFactory;
    private readonly ILogger<PreStartupAutomationJob> _logger = logger;
    private readonly JsonSerializerOptions _jsonOptions = jsonOptions.Value.JsonSerializerOptions;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.JobStarted(nameof(PreStartupAutomationJob));

        await using var scope = _scopeFactory.CreateAsyncScope();

        var ctx = scope.ServiceProvider.GetRequiredService<LorisDbContext>();
        var pipeline = scope.ServiceProvider.GetRequiredService<IAutomationPipeline>();

        var automations = await ctx.Automations.ToListAsync(cancellationToken);

        var dtos = new List<AutomationDto>(automations.Count);
        foreach (var automation in automations)
        {
            try
            {
                dtos.Add(AutomationDto.FromModel(automation, _jsonOptions));
            }
            catch (JsonException ex)
            {
                _logger.AutomationDeserializationError(ex, automation.AutomationId);
            }
        }

        // working automations should compile and be applied anyway
        var errors = await pipeline.ApplyAsync(dtos, ignoreInvalidRules: true, cancellationToken);
        if (errors.Count > 0)
        {
            _logger.AutomationErrors(errors.Count, errors);
        }

        _logger.JobFinished(nameof(PreStartupAutomationJob));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
