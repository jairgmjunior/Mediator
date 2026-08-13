# Mediator

Internal library that supports the **CQRS (Command Query Responsibility Segregation)** pattern.

It provides abstractions for `Command`, `Query`, their respective *handlers*, a mediator (`IMediatorHandler`) for dispatching commands and queries, and automatic transaction management for commands.

## Project Structure

Classes are organized by functionality:

```text
Mediator/
├── Commands/             Mediator.Commands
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
├── DI/                   Mediator.DI
│   ├── MediatorRegistry.cs
│   └── MediatorServiceCollectionExtensions.cs
└── Transactions/         Mediator.Transactions
    └── ITransactionManager.cs
```

Each folder corresponds to a `Mediator` sub-namespace.

When consuming the package, import only the namespaces required by your implementation, for example:

```csharp
using Mediator.Commands;
using Mediator.Queries;
using Mediator.Handler;
```

## Concepts

### Command

A **Command** represents an intention to change the system state (write operation).

Commands are processed within a transaction automatically managed by `ITransactionManager`.

### Query

A **Query** represents a data read operation.

Queries do not participate in transactions.

### CommandHandlerBase / QueryHandlerBase

`CommandHandlerBase<TCommand, TResponse>` and `QueryHandlerBase<TQuery, TResponse>` are abstract base classes that implement the common execution flow.

They are responsible for:

- Starting, committing, and rolling back transactions for commands.
- Executing the corresponding handler.
- Catching exceptions.
- Building the appropriate response.

### IResponse / ResponseBase

`IResponse` and `ResponseBase` define the response contract, including:

- `Success`
- `Exception`

The library provides ready-to-use implementations:

- `CommandResponse`
- `CommandResponse<TData>`
- `QueryResponse`
- `QueryResponse<TData>`

### IMediatorHandler

`IMediatorHandler` is the single entry point used by controllers and services to send commands and queries.

This prevents callers from depending directly on concrete handlers.

### ITransactionManager

`ITransactionManager` defines the transaction management abstraction.

It should be implemented by the infrastructure layer, for example:

```csharp
EfTransactionManager
```

It is responsible for operations such as:

- `BeginAsync`
- `CommitAsync`
- `RollbackAsync`

---

## Installation / Dependency Injection Registration

Register the mediator and each command/handler or query/handler pair:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Mediator.DI;

public static class Bootstrapper
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatorHandler();

        services.AddCommand<
            RegisterNotificationCommand,
            RegisterNotificationCommandHandler,
            CommandResponse>();

        services.AddQuery<
            ViewNotificationQuery,
            ViewNotificationQueryHandler,
            QueryResponse<NotificationViewModel>>();

        return services;
    }
}
```

You also need to register an implementation of `ITransactionManager`, usually in the infrastructure layer:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Mediator.Transactions;

services.AddScoped<ITransactionManager, EfTransactionManager>();
```

---

## How to Implement a Command

### 1. Create the Command

Create a class that inherits from `Command`:

```csharp
using Mediator.Commands;

public class RegisterNotificationCommand : Command
{
    public RegisterNotificationCommand(
        string applicant,
        string description)
    {
        Applicant = applicant;
        Description = description;
    }

    public string Applicant { get; }

    public string Description { get; }
}
```

### 2. Create the Command Handler

Create a handler that inherits from:

```csharp
CommandHandlerBase<TCommand, TResponse>
```

Example:

```csharp
using System.Threading.Tasks;
using Mediator.Commands;
using Mediator.Transactions;

public class RegisterNotificationCommandHandler
    : CommandHandlerBase<RegisterNotificationCommand, CommandResponse>
{
    private readonly INotificationRepository _repository;

    public RegisterNotificationCommandHandler(
        ITransactionManager transactionManager,
        INotificationRepository repository)
        : base(transactionManager)
    {
        _repository = repository;
    }

    protected override async Task<CommandResponse> HandleAsync(
        RegisterNotificationCommand command)
    {
        var notification = new Notification(
            command.Applicant,
            command.Description);

        await _repository.AddAsync(notification);

        return CommandResponseOk();
    }
}
```

### Returning Data from a Command

If the command needs to return data, use `CommandResponse<TData>`.

For example:

```csharp
public class RegisterNotificationCommandHandler
    : CommandHandlerBase<
        RegisterNotificationCommand,
        CommandResponse<int>>
{
    protected override async Task<CommandResponse<int>> HandleAsync(
        RegisterNotificationCommand command)
    {
        var notification = new Notification(
            command.Applicant,
            command.Description);

        await _repository.AddAsync(notification);

        return CommandResponseOk(notification.Id);
    }
}
```

> **Note:** `HandleAsync` does not need to manage transactions directly.
>
> `CommandHandlerBase` automatically calls `BeginAsync` and `CommitAsync` around the execution of `HandleAsync`.
>
> If an exception occurs, `RollbackAsync` is called and the handler returns a response with:
>
> ```text
> Success = false
> Exception = <captured exception>
> ```

### 3. Register the Command

Register the command and its handler in the bootstrapper:

```csharp
services.AddCommand<
    RegisterNotificationCommand,
    RegisterNotificationCommandHandler,
    CommandResponse<int>>();
```

---

## How to Implement a Query

### 1. Create the Query

Create a class that inherits from `Query`:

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

### 2. Create the Query Handler

Create a handler that inherits from:

```csharp
QueryHandlerBase<TQuery, TResponse>
```

Example:

```csharp
using System.Threading.Tasks;
using Mediator.Queries;

public class ViewNotificationQueryHandler
    : QueryHandlerBase<
        ViewNotificationQuery,
        QueryResponse<NotificationViewModel>>
{
    private readonly INotificationRepository _repository;

    public ViewNotificationQueryHandler(
        INotificationRepository repository)
    {
        _repository = repository;
    }

    protected override async Task<QueryResponse<NotificationViewModel>> HandleAsync(
        ViewNotificationQuery query)
    {
        var notification = await _repository.GetByIdAsync(query.Id);

        var viewModel = NotificationViewModel.FromEntity(notification);

        return QueryResponseOk(viewModel);
    }
}
```

### 3. Register the Query

Register the query and its handler in the bootstrapper:

```csharp
services.AddQuery<
    ViewNotificationQuery,
    ViewNotificationQueryHandler,
    QueryResponse<NotificationViewModel>>();
```

---

## Using IMediatorHandler

Controllers and services should use `IMediatorHandler` to dispatch commands and queries instead of directly invoking their handlers.

Example using an ASP.NET Core Controller:

```csharp
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Mediator.Handler;

[Route("[controller]")]
[ApiController]
public class NotificationController : ControllerBase
{
    private readonly IMediatorHandler _mediatorHandler;

    public NotificationController(
        IMediatorHandler mediatorHandler)
    {
        _mediatorHandler = mediatorHandler;
    }

    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterNotificationRequest request)
    {
        var command = new RegisterNotificationCommand(
            request.Applicant,
            request.Description);

        var response = await _mediatorHandler.SendCommand(command);

        return response.Success
            ? Ok(response)
            : BadRequest(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> View(int id)
    {
        var query = new ViewNotificationQuery(id);

        var response = await _mediatorHandler.SendQuery(query);

        return response.Success
            ? Ok(response)
            : NotFound(response);
    }
}
```

The controller only knows about:

```text
Controller
    ↓
IMediatorHandler
    ↓
Command / Query
    ↓
Handler
```

The controller does not need to know which concrete handler processes the request.

---

## Transaction Flow

Commands automatically execute within a transaction.

The execution flow is approximately:

```text
SendCommand
    │
    ▼
CommandHandlerBase
    │
    ├── BeginAsync()
    │
    ▼
HandleAsync(command)
    │
    ├── Success
    │      │
    │      └── CommitAsync()
    │
    └── Exception
           │
           └── RollbackAsync()
                  │
                  ▼
            Success = false
            Exception = exception
```

Queries have a simpler flow because they do not participate in transactions:

```text
SendQuery
    │
    ▼
QueryHandlerBase
    │
    ▼
HandleAsync(query)
    │
    ├── Success
    │
    └── Exception
           │
           ▼
     Success = false
     Exception = exception
```

---

## Error Handling

Both `CommandHandlerBase` and `QueryHandlerBase` catch exceptions thrown inside `HandleAsync`.

Instead of propagating the exception to the caller, they return an instance of `TResponse` containing:

```text
Success = false
Exception = <original exception>
```

Therefore, there is no need — and it is generally not recommended — to wrap the body of `HandleAsync` in a generic `try/catch` block.

For example, avoid:

```csharp
protected override async Task<CommandResponse> HandleAsync(
    RegisterNotificationCommand command)
{
    try
    {
        await _repository.AddAsync(...);

        return CommandResponseOk();
    }
    catch (Exception)
    {
        // Generic exception handling is unnecessary here.
        throw;
    }
}
```

Instead, allow the exception to propagate naturally:

```csharp
protected override async Task<CommandResponse> HandleAsync(
    RegisterNotificationCommand command)
{
    await _repository.AddAsync(...);

    return CommandResponseOk();
}
```

The base handler will take care of exception handling.

### Rollback Failures

For commands, if `RollbackAsync` also fails, the original business exception is preserved.

The rollback exception is suppressed to prevent it from masking the root cause of the original failure.

---

## Quick Namespace Reference

| I need... | Namespace |
|---|---|
| `Command` | `Mediator.Commands` |
| `CommandHandlerBase<,>` | `Mediator.Commands` |
| `CommandResponse` | `Mediator.Commands` |
| `CommandResponse<T>` | `Mediator.Commands` |
| `Query` | `Mediator.Queries` |
| `QueryHandlerBase<,>` | `Mediator.Queries` |
| `QueryResponse` | `Mediator.Queries` |
| `QueryResponse<T>` | `Mediator.Queries` |
| `IResponse` | `Mediator.Responses` |
| `IResponse<T>` | `Mediator.Responses` |
| `ResponseBase` | `Mediator.Responses` |
| `IMediatorHandler` | `Mediator.Handler` |
| `AddCommand` | `Mediator.DI` |
| `AddQuery` | `Mediator.DI` |
| `AddMediatorHandler` | `Mediator.DI` |
| `ITransactionManager` | `Mediator.Transactions` |
