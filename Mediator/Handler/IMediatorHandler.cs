using Mediator.Commands;
using Mediator.Queries;
using Mediator.Responses;

namespace Mediator.Handler;

public interface IMediatorHandler
{
    Task<IResponse> SendCommand(Command command);
    Task<IResponse> SendQuery(Query query);
}
