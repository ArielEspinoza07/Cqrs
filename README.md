# ArielEspinoza.Cqrs

[![CI](https://github.com/ArielEspinoza07/Cqrs/actions/workflows/ci.yml/badge.svg)](https://github.com/ArielEspinoza07/Cqrs/actions/workflows/ci.yml)
[![NuGet Version](https://img.shields.io/nuget/v/ArielEspinoza.Cqrs)](https://www.nuget.org/packages/ArielEspinoza.Cqrs)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ArielEspinoza.Cqrs)](https://www.nuget.org/packages/ArielEspinoza.Cqrs)
[![License](https://img.shields.io/github/license/ArielEspinoza07/Cqrs)](https://github.com/ArielEspinoza07/Cqrs/blob/main/LICENSE)

A lightweight, modular CQRS library for .NET seamlessly integrated with `ArielEspinoza.Results`.

## Packages

- **`ArielEspinoza.Cqrs`**: Core abstractions (`ICommand`, `IQuery`, `ICommandHandler`, `IQueryHandler`) and automatic dependency injection registration for `IServiceCollection`.
- **`ArielEspinoza.Cqrs.Streaming`**: Support for streaming queries using `IAsyncEnumerable<T>`.
- **`ArielEspinoza.Cqrs.Behaviors`**: Pipeline behaviors and decorators for cross-cutting concerns (logging, validation, transactions).

## Installation

Install the core package via the .NET CLI:

```bash
dotnet add package ArielEspinoza.Cqrs
```

Optionally, install the satellite packages as needed:

```bash
dotnet add package ArielEspinoza.Cqrs.Streaming
dotnet add package ArielEspinoza.Cqrs.Behaviors
```

---

## Quick Start (`ArielEspinoza.Cqrs`)

### 1. Define Commands, Queries, and Handlers

```csharp
using ArielEspinoza.Cqrs;
using ArielEspinoza.Results;

// Command without return value
public sealed record DeleteOrderCommand(Guid OrderId) : ICommand;

public sealed class DeleteOrderCommandHandler : ICommandHandler<DeleteOrderCommand>
{
    public async Task<Result> HandleAsync(DeleteOrderCommand command, CancellationToken ct)
    {
        // Business logic here
        return Result.Success();
    }
}

// Command with return value
public sealed record CreateOrderCommand(string CustomerId, decimal Amount) : ICommand<Guid>;

public sealed class CreateOrderCommandHandler : ICommandHandler<CreateOrderCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateOrderCommand command, CancellationToken ct)
    {
        var orderId = Guid.NewGuid();
        return Result.Success(orderId);
    }
}

// Query
public sealed record GetOrderByIdQuery(Guid OrderId) : IQuery<OrderDto>;

public sealed class GetOrderByIdQueryHandler : IQueryHandler<GetOrderByIdQuery, OrderDto>
{
    public async Task<Result<OrderDto>> HandleAsync(GetOrderByIdQuery query, CancellationToken ct)
    {
        var dto = new OrderDto(query.OrderId, "Confirmed");
        return Result.Success(dto);
    }
}
```

### 2. Register Handlers in `Program.cs`

`AddCqrs` scans the specified assemblies and registers all handlers with a **Scoped** lifetime.

```csharp
using ArielEspinoza.Cqrs;

builder.Services.AddCqrs(typeof(Program).Assembly);
```

A command or query has exactly one handler. Scanning an assembly again is safe: handlers already registered, also
those decorated by `UseCqrsBehaviors()`, are skipped. A second handler class for the same command or query throws an
`InvalidOperationException` that names both, instead of silently replacing the first one. To replace a handler in
tests, call `AddCqrs` first and then `services.Replace(...)`.

---

## Streaming Queries (`ArielEspinoza.Cqrs.Streaming`)

Use `IStreamQuery<TResponse>` and `IStreamQueryHandler<TQuery, TResponse>` to stream large datasets asynchronously using `IAsyncEnumerable<T>`.

### 1. Define a Stream Query and Handler

```csharp
using System.Runtime.CompilerServices;
using ArielEspinoza.Cqrs.Streaming;

public sealed record ExportOrdersStreamQuery(DateTime From) : IStreamQuery<OrderDto>;

public sealed class ExportOrdersStreamQueryHandler : IStreamQueryHandler<ExportOrdersStreamQuery, OrderDto>
{
    public async IAsyncEnumerable<OrderDto> HandleAsync(
        ExportOrdersStreamQuery query,
        [EnumeratorCancellation] CancellationToken ct)
    {
        // Yield items asynchronously as they are read
        yield return new OrderDto(Guid.NewGuid(), "Completed");
        await Task.CompletedTask;
    }
}
```

### 2. Register Streaming Handlers in `Program.cs`

```csharp
using ArielEspinoza.Cqrs.Streaming;

builder.Services.AddCqrsStreaming(typeof(Program).Assembly);
```

As with `AddCqrs`, each stream query has exactly one handler: scanning again is safe, and a second handler class
throws.

---

## Pipeline Behaviors (`ArielEspinoza.Cqrs.Behaviors`)

Use `IPipelineBehavior<TRequest>` (for commands returning `Result`) and `IPipelineBehavior<TRequest, TResponse>` (for commands and queries returning `Result<TResponse>`) to wrap handler execution.

### 1. Define a Behavior

```csharp
using ArielEspinoza.Cqrs.Behaviors;
using ArielEspinoza.Results;
using Microsoft.Extensions.Logging;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TRequest request,
        PipelineNextHandler<TResponse> nextHandler,
        CancellationToken ct)
    {
        logger.LogInformation("Handling {RequestName}", typeof(TRequest).Name);

        var result = await nextHandler();

        logger.LogInformation("Handled {RequestName} with IsSuccess={IsSuccess}", typeof(TRequest).Name, result.IsSuccess);

        return result;
    }
}
```

### 2. Register Behaviors in `Program.cs`

Register your handlers first, add the behaviors in the exact order you want them to wrap execution, and call `UseCqrsBehaviors()`.

```csharp
using ArielEspinoza.Cqrs;
using ArielEspinoza.Cqrs.Behaviors;

builder.Services.AddCqrs(typeof(Program).Assembly);

builder.Services.AddCqrsBehavior(typeof(LoggingBehavior<,>));
builder.Services.UseCqrsBehaviors();
```

- `UseCqrsBehaviors()` wraps the handlers registered **before** it is called, and throws if there are none. It is safe to call again after registering more handlers: only the new ones are wrapped.
- Open generic behaviors must declare the same generic parameters as the interface they implement (`Behavior<TRequest> : IPipelineBehavior<TRequest>` or `Behavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>`). For a behavior that only applies to some requests or responses, register a closed type such as `typeof(AuditBehavior<CreateOrderCommand>)`.
- Decorated handlers keep their lifetime and are still disposed with their scope.

## License

This project is licensed under the MIT License.