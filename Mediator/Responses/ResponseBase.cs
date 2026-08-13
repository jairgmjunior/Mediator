namespace Mediator.Responses;

public abstract class ResponseBase : IResponse
{
    public bool Success { get; private set; } = true;
    public Exception Exception { get; private set; }

    internal void MarkFailed(Exception exception)
    {
        Success = false;
        Exception = exception;
    }
}
