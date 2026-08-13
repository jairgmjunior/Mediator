using Mediator.Responses;

namespace Mediator.Queries;

public abstract class QueryHandlerBase<TQuery, TResponse>
        where TQuery : Query
        where TResponse : ResponseBase, new()
{
    protected abstract Task<TResponse> HandleAsync(TQuery query);

    internal async Task<IResponse> InvokeAsync(Query query)
    {
        try
        {
            return await HandleAsync((TQuery)query);
        }
        catch (Exception ex)
        {
            var failedResponse = new TResponse();
            failedResponse.MarkFailed(ex);
            return failedResponse;
        }
    }

    protected QueryResponse QueryResponseOk() => new QueryResponse();

    protected QueryResponse<TData> QueryResponseOk<TData>(TData data) => new QueryResponse<TData>(data);
}
