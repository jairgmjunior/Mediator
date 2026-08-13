# Mediator

Biblioteca interna de suporte ao padrão CQRS (Command Query Responsibility Segregation). Fornece as abstrações de `Command`, `Query`, seus respectivos *handlers*, um mediador (`IMediatorHandler`) para despachar comandos/queries e gerenciamento automático de transação para comandos.

## Estrutura do projeto

As classes são organizadas por funcionalidade:

```
Mediator/
├── Commands/            Mediator.Commands
│   ├── Command.cs
│   ├── CommandHandlerBase.cs
│   └── CommandResponse.cs
├── Queries/              Mediator.Queries
│   ├── Query.cs
│   ├── QueryHandlerBase.cs
│   └── QueryResponse.cs
├── Responses/            Mediator.Responses
│   ├── IResponse.cs
│   └── ResponseBase.cs
├── Handler/              Mediator.Handler
│   ├── IMediatorHandler.cs
│   └── DispatchingMediatorHandler.cs
├── DI/   Mediator.DI
│   ├── MediatorRegistry.cs
│   └── MediatorServiceCollectionExtensions.cs
└── Transactions/          Mediator.Transactions
    └── ITransactionManager.cs
```

Cada pasta corresponde a um sub-namespace de `Mediator`. Ao consumir o pacote, importe apenas os namespaces referentes ao que for usar (ex.: `Mediator.Commands`, `Mediator.Queries`, `Mediator.Handler`).

## Conceitos

- **Command**: representa uma intenção de alterar o estado do sistema (escrita). Processado dentro de uma transação gerenciada automaticamente por `ITransactionManager`.
- **Query**: representa uma leitura de dados. Não participa de transação.
- **CommandHandlerBase<TCommand, TResponse>** / **QueryHandlerBase<TQuery, TResponse>**: classes base abstratas que implementam o fluxo de execução (begin/commit/rollback para comandos, captura de exceções, montagem da resposta).
- **IResponse / ResponseBase**: contrato de resposta com `Success` e `Exception`. `CommandResponse`/`QueryResponse` (e suas variantes genéricas `CommandResponse<TData>` / `QueryResponse<TData>`) são implementações prontas.
- **IMediatorHandler**: ponto único de entrada usado pelos controllers/serviços para enviar comandos e queries, sem conhecer os handlers concretos.
- **ITransactionManager**: abstração implementada pela camada de infraestrutura (ex.: `EfTransactionManager`) para begin/commit/rollback.

## Instalação / Registro no DI

Registre o mediador e cada par comando/handler ou query/handler:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Mediator.DI;

public static class Bootstrapper
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatorHandler();

        services.AddCommand<RegisterNotificationCommand, RegisterNotificationCommandHandler, CommandResponse>();
        services.AddQuery<ViewNotificationQuery, ViewNotificationQueryHandler, QueryResponse<NotificationViewModel>>();

        return services;
    }
}
```

Também é necessário registrar uma implementação de `ITransactionManager` (normalmente na camada de infraestrutura):

```csharp
using Microsoft.Extensions.DependencyInjection;
using Mediator.Transactions;

services.AddScoped<ITransactionManager, EfTransactionManager>();
```

## Como implementar um Command

1. Crie a classe do comando herdando de `Command`:

```csharp
using Mediator.Commands;


public class RegisterNotificationCommand : Command
{
    public RegisterNotificationCommand(string applicant, string description)
    {
        Applicant = applicant;
        Description = description;
    }

    public string Applicant { get; }
    public string Description { get; }
}
```

2. Crie o handler herdando de `CommandHandlerBase<TCommand, TResponse>`:

```csharp
using System.Threading.Tasks;
using Mediator.Commands;
using Mediator.Transactions;

public class RegisterNotificationCommandHandler
    : CommandHandlerBase<RegisterNotificationCommand, CommandResponse>
{
    private readonly INotificacaoRepository _repository;

    public RegisterNotificationCommandHandler(
        ITransactionManager transactionManager,
        INotificacaoRepository repository)
        : base(transactionManager)
    {
        _repository = repository;
    }

    protected override async Task<CommandResponse> HandleAsync(RegisterNotificationCommand command)
    {
        var notification = new Notification(command.Applicant, command.Description);
        await _repository.AddAsync(notification);

        return CommandResponseOk();
    }
}

```

Se o comando precisar devolver dados, use `CommandResponse<TData>`:

```csharp
public class RegisterNotificationCommandHandler
    : CommandHandlerBase<RegisterNotificationCommand, CommandResponse<int>>
{
    protected override async Task<CommandResponse<int>> HandleAsync(RegisterNotificationCommand command)
    {
        var notificacao = new Notificacao(command.Requerente, command.Descricao);
        await _repository.AdicionarAsync(notificacao);

        return CommandResponseOk(notificacao.Id);
    }
}
```

> `HandleAsync` não precisa se preocupar com transação: `CommandHandlerBase` chama `BeginAsync`/`CommitAsync` ao redor do método e `RollbackAsync` em caso de exceção, retornando uma resposta com `Success = false` e a exceção capturada em `Exception`.

3. Registre o comando no bootstrapper:

```csharp
services.AddCommand<RegisterNotificationCommand, RegisterNotificationCommandHandler, CommandResponse<int>>();
```

## Como implementar uma Query

1. Crie a classe da query herdando de `Query`:

```csharp
using Mediator.Queries;

public class ViewNotificationQuery : Query
{
    public ViewNotificationQuery(int id)
    {
        Id = id;
    }

    public int Id { get; }
}

```

2. Crie o handler herdando de `QueryHandlerBase<TQuery, TResponse>`:

```csharp
using System.Threading.Tasks;
using Mediator.Queries;

public class ViewNotificationQueryHandler
    : QueryHandlerBase<ViewNotificationQuery, QueryResponse<NotificationViewModel>>
{
    private readonly INotificationRepository _repository;

    public ViewNotificationQueryHandler(INotificationRepository repository)
    {
        _repository = repository;
    }

    protected override async Task<QueryResponse<NotificationViewModel>> HandleAsync(ViewNotificationQuery query)
    {
        var notification = await _repository.GetByIdAsync(query.Id);
        var viewModel = NotificationViewModel.FromEntity(notification);

        return QueryResponseOk(viewModel);
    }
}

```

3. Registre a query no bootstrapper:

```csharp
services.AddQuery<ViewNotificationQuery, ViewNotificationQueryHandler, QueryResponse<NotificationViewModel>>();
```

## Consumindo via IMediatorHandler (ex.: em um Controller)

```csharp
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Mediator;


[Route("[controller]")]
[ApiController]
public class NotificationController : ControllerBase
{
    private readonly IMediatorHandler _mediatorHandler;

    public NotificationController(IMediatorHandler mediatorHandler)
    {
        _mediatorHandler = mediatorHandler;
    }

    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterNotificationRequest request)
    {
        var command = new RegisterNotificationCommand(request.Applicant, request.Description);
        var response = await _mediatorHandler.SendCommand(command);

        return response.Success ? Ok(response) : BadRequest(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Visualize(int id)
    {
        var query = new ViewNotificationQuery(id);
        var response = await _mediatorHandler.SendQuery(query);

        return response.Success ? Ok(response) : NotFound(response);
    }
}
```

## Tratamento de erros

Tanto `CommandHandlerBase` quanto `QueryHandlerBase` capturam exceções lançadas dentro de `HandleAsync`. Em vez de propagar a exceção para o chamador, elas retornam uma instância de `TResponse` com:

- `Success = false`
- `Exception` preenchido com a exceção original

Não é necessário (nem recomendado) envolver o corpo de `HandleAsync` em `try/catch` apenas para tratar falhas genéricas — deixe a exceção subir naturalmente.

Para comandos, se o `RollbackAsync` também falhar, a exceção original de negócio é preservada e a falha do rollback é silenciada (evita mascarar a causa raiz do erro).

## Referências rápidas de namespace

| Preciso de... | using |
|---|---|
| `Command`, `CommandHandlerBase<,>`, `CommandResponse[<T>]` | `Mediator.Commands` |
| `Query`, `QueryHandlerBase<,>`, `QueryResponse[<T>]` | `Mediator.Queries` |
| `IResponse`, `IResponse<T>`, `ResponseBase` | `Mediator.Responses` |
| `IMediatorHandler` | `Mediator.Mediator` |
| `AddCommand`, `AddQuery`, `AddMediatorHandler` | `Mediator.DI` |
| `ITransactionManager` | `Mediator.Transactions` |
