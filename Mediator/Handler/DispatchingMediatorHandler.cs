using Mediator.Commands;
using Mediator.DI;
using Mediator.Queries;
using Mediator.Responses;

namespace Mediator.Handler;

internal sealed class DispatchingMediatorHandler : IMediatorHandler
{
    private readonly IServiceProvider _serviceProvider;

    public DispatchingMediatorHandler(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<IResponse> SendCommand(Command command) =>
        MediatorRegistry.DispatchCommand(_serviceProvider, command);

    public Task<IResponse> SendQuery(Query query) =>
        MediatorRegistry.DispatchQuery(_serviceProvider, query);
}
