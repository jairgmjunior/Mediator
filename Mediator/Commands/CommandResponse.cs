using Mediator.Responses;

namespace Mediator.Commands;

public class CommandResponse : ResponseBase
{
}

public class CommandResponse<TData> : ResponseBase, IResponse<TData>
{
    public TData Data { get; private set; }

    public CommandResponse()
    {
    }

    public CommandResponse(TData data)
    {
        Data = data;
    }
}
