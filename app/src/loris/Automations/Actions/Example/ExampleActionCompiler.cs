using Loris.Results;

namespace Loris.Automations.Actions.Example;

public class ExampleActionCompiler : ActionCompilerBase<ExampleActionDto>
{
    // see Triggers/Example for full example
    protected override Func<CancellationToken, Task<Result<IActionDto>>> Compile(
        ExampleActionDto dto,
        LookupContext? lookup
    ) =>
        (token) =>
            Task.Run(
                () =>
                {
                    Console.WriteLine("This is an example action");
                    return Result<IActionDto>.Success(dto);
                },
                token
            );

    // see Triggers/Example for full example
    protected override async Task<BlockValidationResult> ValidateAsync(
        ExampleActionDto dto,
        CancellationToken cancellationToken
    ) => BlockValidationResult.Success();
}
