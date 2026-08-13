using Mediator.Commands;
using Mediator.Handler;
using Mediator.Queries;
using Mediator.Responses;
using Microsoft.Extensions.DependencyInjection;

namespace Mediator.DI;

public static class MediatorServiceCollenctionExtensions
{
    public static IServiceCollection AddCommand<TCommand, THandler, TResponse>(this IServiceCollection services)
            where TCommand : Command
            where THandler : CommandHandlerBase<TCommand, TResponse>
            where TResponse : ResponseBase, new()
    {
        services.AddTransient<THandler>();
        MediatorRegistry.RegisterCommand<TCommand, THandler, TResponse>();
        return services;
    }

    public static IServiceCollection AddQuery<TQuery, THandler, TResponse>(this IServiceCollection services)
        where TQuery : Query
        where THandler : QueryHandlerBase<TQuery, TResponse>
        where TResponse : ResponseBase, new()
    {
        services.AddTransient<THandler>();
        MediatorRegistry.RegisterQuery<TQuery, THandler, TResponse>();
        return services;
    }

    public static IServiceCollection AddMediatorHandler(this IServiceCollection services)
    {
        services.AddScoped<IMediatorHandler, DispatchingMediatorHandler>();
        return services;
    }
}
