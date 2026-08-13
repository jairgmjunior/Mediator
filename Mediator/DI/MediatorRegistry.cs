using Mediator.Commands;
using Mediator.Queries;
using Mediator.Responses;
using Microsoft.Extensions.DependencyInjection;

namespace Mediator.DI;

internal static class MediatorRegistry
{
    private static readonly Dictionary<Type, Func<IServiceProvider, Command, Task<IResponse>>> CommandDispatchers = new();
    private static readonly Dictionary<Type, Func<IServiceProvider, Query, Task<IResponse>>> QueryDispatchers = new();

    public static void RegisterCommand<TCommand, THandler, TResponse>()
        where TCommand : Command
        where THandler : CommandHandlerBase<TCommand, TResponse>
        where TResponse : ResponseBase, new()
    {
        CommandDispatchers[typeof(TCommand)] = (provider, command) =>
        {
            var handler = provider.GetRequiredService<THandler>();
            return handler.InvokeAsync(command);
        };
    }

    public static void RegisterQuery<TQuery, THandler, TResponse>()
        where TQuery : Query
        where THandler : QueryHandlerBase<TQuery, TResponse>
        where TResponse : ResponseBase, new()
    {
        QueryDispatchers[typeof(TQuery)] = (provider, query) =>
        {
            var handler = provider.GetRequiredService<THandler>();
            return handler.InvokeAsync(query);
        };
    }

    public static Task<IResponse> DispatchCommand(IServiceProvider provider, Command command)
    {
        if (!CommandDispatchers.TryGetValue(command.GetType(), out var dispatch))
        {
            throw new InvalidOperationException(
                $"Nenhum handler registrado para o comando '{command.GetType().Name}'.");
        }

        return dispatch(provider, command);
    }

    public static Task<IResponse> DispatchQuery(IServiceProvider provider, Query query)
    {
        if (!QueryDispatchers.TryGetValue(query.GetType(), out var dispatch))
        {
            throw new InvalidOperationException(
                $"Nenhum handler registrado para a query '{query.GetType().Name}'.");
        }

        return dispatch(provider, query);
    }
}
