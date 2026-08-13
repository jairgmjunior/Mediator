using Mediator.Responses;
using Mediator.Transactions;

namespace Mediator.Commands;

public abstract class CommandHandlerBase<TCommand, TResponse>
        where TCommand : Command
        where TResponse : ResponseBase, new()
{
    private readonly ITransactionManager _transactionManager;

    protected CommandHandlerBase(ITransactionManager transactionManager)
    {
        _transactionManager = transactionManager;
    }

    protected abstract Task<TResponse> HandleAsync(TCommand command);

    internal async Task<IResponse> InvokeAsync(Command command)
    {
        try
        {
            await _transactionManager.BeginAsync();
            try
            {
                var response = await HandleAsync((TCommand)command);
                await _transactionManager.CommitAsync();
                return response;
            }
            catch
            {
                try
                {
                    await _transactionManager.RollbackAsync();
                }
                catch
                {
                    // preserva a excecao original de negocio; a falha do rollback e um problema secundario
                }
                throw;
            }
        }
        catch (Exception ex)
        {
            var failedResponse = new TResponse();
            failedResponse.MarkFailed(ex);
            return failedResponse;
        }
    }

    protected CommandResponse CommandResponseOk() => new CommandResponse();

    protected CommandResponse<TData> CommandResponseOk<TData>(TData data) => new CommandResponse<TData>(data);
}
