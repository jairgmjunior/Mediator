using Mediator.Responses;

namespace Mediator.Queries;

public class QueryResponse : ResponseBase
{
}

public class QueryResponse<TData> : ResponseBase, IResponse<TData>
{
    public TData Data { get; private set; }

    public QueryResponse()
    {
    }

    public QueryResponse(TData data)
    {
        Data = data;
    }
}
