namespace Mediator.Responses;

public interface IResponse
{
    bool Success { get; }
    Exception Exception { get; }
}

public interface IResponse<out TData> : IResponse
{
    TData Data { get; }
}
