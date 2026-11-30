using Loris.Protocol;

namespace Loris.Contracts.Function;

public record FunctionResponse
{
    public Guid FunctionId { get; init; }
    public int DeviceFunctionId { get; init; }
    public string Name { get; init; } = null!;
    public string Description { get; init; } = null!;
    public FuncArgType ArgType { get; init; }

    public static FunctionResponse FromModel(Models.Function function)
    {
        return new FunctionResponse
        {
            FunctionId = function.FunctionId,
            DeviceFunctionId = function.DeviceFunctionId,
            Name = function.Name,
            Description = function.Description,
            ArgType = function.ArgType,
        };
    }
}
