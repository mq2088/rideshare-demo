# Rideshare Demo Implementation Plan

> **For agentic workers:** REQUIRED: Use superpowers:subagent-driven-development (if subagents available) or superpowers:executing-plans to implement this plan. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a working .NET 9 ride-sharing microservices demo showcasing API Gateway, gRPC, CQRS, MassTransit Saga, event-driven messaging, and observability — runnable with `docker compose up`.

**Architecture:** Five services (API Gateway, Booking, Driver, Notification, Billing) communicate via YARP routing, gRPC (Booking→Driver), and MassTransit+RabbitMQ events. A MassTransit Saga State Machine in the Booking Service orchestrates the booking lifecycle with PostgreSQL-persisted state.

**Tech Stack:** .NET 9, YARP, MediatR, MassTransit, RabbitMQ, EF Core 9, PostgreSQL, Redis, gRPC (Grpc.AspNetCore), Serilog, OpenTelemetry, Jaeger, xUnit, Moq, TestContainers, Docker Compose, Kubernetes YAML

---

## File Map

```
RideshareDemo.sln
.gitignore
docker-compose.yml
demo.ps1  /  demo.sh

src/
  Shared/Contracts/
    Shared.Contracts.csproj
    IBookingRequested.cs
    IDriverFound.cs
    INoDriverAvailable.cs
    IBookingConfirmedEvent.cs
    IBookingCancelledEvent.cs
    driver.proto

  DriverService/
    DriverService.csproj        Program.cs  appsettings.json  Dockerfile
    Controllers/DriversController.cs        # POST/DELETE /api/drivers/{id}/available
    Grpc/DriverGrpcService.cs               # FindAvailableDriver gRPC implementation
    Infrastructure/RedisDriverRepository.cs # Redis read/write

  BookingService/
    BookingService.csproj       Program.cs  appsettings.json  Dockerfile
    Domain/Booking.cs                       # Booking aggregate
    Domain/BookingStatus.cs
    Commands/CreateBookingCommand.cs
    Commands/CreateBookingCommandHandler.cs
    Queries/GetBookingByIdQuery.cs
    Queries/GetBookingByIdQueryHandler.cs
    Queries/BookingDetailsReadModel.cs      # EF Core entity (read table)
    Saga/BookingSaga.cs                     # MassTransit state machine
    Saga/BookingSagaState.cs                # EF Core entity (saga state table)
    Infrastructure/BookingDbContext.cs
    Infrastructure/DriverServiceGrpcClient.cs
    Infrastructure/Migrations/              # EF Core migrations (generated)
    Controllers/BookingsController.cs

  NotificationService/
    NotificationService.csproj  Program.cs  appsettings.json  Dockerfile
    Consumers/BookingConfirmedConsumer.cs
    Consumers/BookingCancelledConsumer.cs

  BillingService/
    BillingService.csproj       Program.cs  appsettings.json  Dockerfile
    Consumers/BookingConfirmedConsumer.cs

  ApiGateway/
    ApiGateway.csproj           Program.cs  appsettings.json  Dockerfile
    Middleware/JwtValidationMiddleware.cs

tests/
  BookingService.UnitTests/
    BookingService.UnitTests.csproj
    Saga/BookingSagaTests.cs
    Commands/CreateBookingCommandHandlerTests.cs
    Queries/GetBookingByIdQueryHandlerTests.cs

  BookingService.IntegrationTests/
    BookingService.IntegrationTests.csproj
    BookingIntegrationTests.cs

  E2E/
    E2E.csproj
    RideBookingE2ETests.cs

k8s/
  api-gateway/      deployment.yaml  service.yaml  configmap.yaml  secret.yaml
  booking-service/  deployment.yaml  service.yaml  configmap.yaml  secret.yaml  hpa.yaml
  driver-service/   deployment.yaml  service.yaml  configmap.yaml  secret.yaml
  notification-service/  deployment.yaml  service.yaml  configmap.yaml
  billing-service/       deployment.yaml  service.yaml  configmap.yaml
  infrastructure/   namespace.yaml  postgres.yaml  redis.yaml  rabbitmq.yaml  jaeger.yaml
```

---

## Task 1: Solution & Repo Setup

**Files:**
- Create: `RideshareDemo.sln`
- Create: `.gitignore`
- Create: all project directories

- [ ] **Step 1: Initialise git repo and solution**

```bash
cd C:/Users/whalebeep/Repos/mq2088/rideshare-demo
git init
dotnet new sln -n RideshareDemo
```

- [ ] **Step 2: Create all project directories**

```bash
mkdir -p src/Shared/Contracts
mkdir -p src/ApiGateway
mkdir -p src/BookingService/{Domain,Commands,Queries,Saga,Infrastructure,Controllers}
mkdir -p src/DriverService/{Controllers,Grpc,Infrastructure}
mkdir -p src/NotificationService/Consumers
mkdir -p src/BillingService/Consumers
mkdir -p tests/BookingService.UnitTests/{Saga,Commands,Queries}
mkdir -p tests/BookingService.IntegrationTests
mkdir -p tests/E2E
mkdir -p k8s/{api-gateway,booking-service,driver-service,notification-service,billing-service,infrastructure}
mkdir -p docs
```

- [ ] **Step 3: Create .gitignore**

```
bin/
obj/
*.user
.vs/
.idea/
*.suo
.env
docs/
run-plan.ps1
.notes.md
```

- [ ] **Step 4: Commit to main**

```bash
git add RideshareDemo.sln .gitignore
git commit -m "chore: initialise solution"
```

---

## Branching Strategy

Each task (or logical group of tasks) is developed on a **feature branch** off `main` and merged back via `--no-ff` to preserve history. Branch naming convention: `feature/<short-name>`.

| Branch | Tasks | Merges after |
|--------|-------|-------------|
| `main` | Task 1 (repo setup) | — |
| `feature/shared-contracts` | Task 2 | Task 2 complete |
| `feature/driver-service` | Task 3 | Task 3 complete |
| `feature/booking-domain` | Task 4 | Task 4 complete |
| `feature/booking-cqrs` | Task 5 | Task 5 complete |
| `feature/booking-saga` | Task 6 | Task 6 complete |
| `feature/booking-api` | Task 7 | Task 7 complete |
| `feature/notification-billing` | Task 8 | Task 8 complete |
| `feature/api-gateway` | Task 9 | Task 9 complete |
| `feature/docker-compose` | Task 10 | Task 10 complete |
| `feature/integration-tests` | Task 11 | Task 11 complete |
| `feature/e2e-tests` | Task 12 | Task 12 complete |
| `feature/k8s-manifests` | Task 13 | Task 13 complete |
| `feature/demo-scripts` | Task 14 | Task 14 complete |
| `main` | Task 15 | Final verification on main |

---

## Task 2: Shared Contracts

**Files:**
- Create: `src/Shared/Contracts/Shared.Contracts.csproj`
- Create: `src/Shared/Contracts/IBookingRequested.cs`
- Create: `src/Shared/Contracts/IDriverFound.cs`
- Create: `src/Shared/Contracts/INoDriverAvailable.cs`
- Create: `src/Shared/Contracts/IBookingConfirmedEvent.cs`
- Create: `src/Shared/Contracts/IBookingCancelledEvent.cs`
- Create: `src/Shared/Contracts/driver.proto`

- [ ] **Step 1: Create feature branch and Contracts project**

```bash
git checkout -b feature/shared-contracts
cd src/Shared/Contracts
dotnet new classlib -n Shared.Contracts -f net9.0
cd ../../..
dotnet sln add src/Shared/Contracts/Shared.Contracts.csproj
```

- [ ] **Step 2: Write message contract interfaces**

`src/Shared/Contracts/IBookingRequested.cs`:
```csharp
namespace Shared.Contracts;

public interface IBookingRequested
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    string PickupLocation { get; }
    string DropoffLocation { get; }
}
```

`src/Shared/Contracts/IDriverFound.cs`:
```csharp
namespace Shared.Contracts;

public interface IDriverFound
{
    Guid BookingId { get; }
    Guid DriverId { get; }
    string DriverName { get; }
}
```

`src/Shared/Contracts/INoDriverAvailable.cs`:
```csharp
namespace Shared.Contracts;

public interface INoDriverAvailable
{
    Guid BookingId { get; }
}
```

`src/Shared/Contracts/IBookingConfirmedEvent.cs`:
```csharp
namespace Shared.Contracts;

public interface IBookingConfirmedEvent
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    Guid DriverId { get; }
    string DriverName { get; }
    string PickupLocation { get; }
    string DropoffLocation { get; }
}
```

`src/Shared/Contracts/IBookingCancelledEvent.cs`:
```csharp
namespace Shared.Contracts;

public interface IBookingCancelledEvent
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    string Reason { get; }
}
```

- [ ] **Step 3: Write the gRPC proto file**

`src/Shared/Contracts/driver.proto`:
```proto
syntax = "proto3";

option csharp_namespace = "Shared.Contracts.Grpc";

package driver;

service DriverService {
  rpc FindAvailableDriver (FindDriverRequest) returns (FindDriverResponse);
}

message FindDriverRequest {
  string booking_id = 1;
  string pickup_location = 2;
}

message FindDriverResponse {
  bool driver_found = 1;
  string driver_id = 2;
  string driver_name = 3;
}
```

- [ ] **Step 4: Commit and merge**

```bash
git add src/Shared/
git commit -m "feat: add shared message contracts and gRPC proto"
git checkout main
git merge --no-ff feature/shared-contracts -m "merge: shared contracts"
```

---

## Task 3: Driver Service

**Files:**
- Create: `src/DriverService/DriverService.csproj`
- Create: `src/DriverService/Program.cs`
- Create: `src/DriverService/appsettings.json`
- Create: `src/DriverService/Infrastructure/RedisDriverRepository.cs`
- Create: `src/DriverService/Controllers/DriversController.cs`
- Create: `src/DriverService/Grpc/DriverGrpcService.cs`
- Create: `src/DriverService/Dockerfile`

- [ ] **Step 1: Create feature branch, project, and add packages**

```bash
git checkout -b feature/driver-service
cd src/DriverService
dotnet new webapi -n DriverService -f net9.0 --no-openapi false
cd ../..
dotnet sln add src/DriverService/DriverService.csproj
cd src/DriverService
dotnet add package Grpc.AspNetCore
dotnet add package StackExchange.Redis
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add reference ../../src/Shared/Contracts/Shared.Contracts.csproj
cd ../..
```

- [ ] **Step 2: Update DriverService.csproj to include the proto file**

In `src/DriverService/DriverService.csproj`, add inside `<ItemGroup>`:
```xml
<Protobuf Include="../Shared/Contracts/driver.proto" GrpcServices="Server" />
```

And add package:
```bash
cd src/DriverService
dotnet add package Grpc.Tools
cd ../..
```

- [ ] **Step 3: Write RedisDriverRepository**

`src/DriverService/Infrastructure/RedisDriverRepository.cs`:
```csharp
using StackExchange.Redis;

namespace DriverService.Infrastructure;

public class RedisDriverRepository(IConnectionMultiplexer redis)
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task SetAvailableAsync(Guid driverId, string driverName)
        => await _db.StringSetAsync($"driver:{driverId}:name", driverName);

    public async Task SetUnavailableAsync(Guid driverId)
        => await _db.KeyDeleteAsync($"driver:{driverId}:name");

    // Returns first available driver or null
    public async Task<(Guid DriverId, string DriverName)?> FindAvailableAsync()
    {
        var server = redis.GetServer(redis.GetEndPoints().First());
        await foreach (var key in server.KeysAsync(pattern: "driver:*:name"))
        {
            var name = await _db.StringGetAsync(key);
            if (name.HasValue)
            {
                var driverId = Guid.Parse(key.ToString().Split(':')[1]);
                return (driverId, name!);
            }
        }
        return null;
    }
}
```

- [ ] **Step 4: Write the gRPC service**

`src/DriverService/Grpc/DriverGrpcService.cs`:
```csharp
using Grpc.Core;
using Shared.Contracts.Grpc;
using DriverService.Infrastructure;

namespace DriverService.Grpc;

// gRPC here because driver lookup is synchronous and time-sensitive.
// Async messaging would add latency the passenger would feel.
public class DriverGrpcService(RedisDriverRepository repository, ILogger<DriverGrpcService> logger)
    : Shared.Contracts.Grpc.DriverService.DriverServiceBase
{
    public override async Task<FindDriverResponse> FindAvailableDriver(
        FindDriverRequest request, ServerCallContext context)
    {
        var driver = await repository.FindAvailableAsync();
        if (driver is null)
        {
            logger.LogInformation("No drivers available for booking {BookingId}", request.BookingId);
            return new FindDriverResponse { DriverFound = false };
        }

        logger.LogInformation("Driver {DriverId} assigned to booking {BookingId}",
            driver.Value.DriverId, request.BookingId);
        return new FindDriverResponse
        {
            DriverFound = true,
            DriverId = driver.Value.DriverId.ToString(),
            DriverName = driver.Value.DriverName
        };
    }
}
```

- [ ] **Step 5: Write DriversController (seeding endpoint)**

`src/DriverService/Controllers/DriversController.cs`:
```csharp
using Microsoft.AspNetCore.Mvc;
using DriverService.Infrastructure;

namespace DriverService.Controllers;

[ApiController]
[Route("api/drivers")]
public class DriversController(RedisDriverRepository repository) : ControllerBase
{
    [HttpPost("{driverId:guid}/available")]
    public async Task<IActionResult> SetAvailable(Guid driverId, [FromBody] SetAvailableRequest req)
    {
        await repository.SetAvailableAsync(driverId, req.DriverName);
        return Ok();
    }

    [HttpDelete("{driverId:guid}/available")]
    public async Task<IActionResult> SetUnavailable(Guid driverId)
    {
        await repository.SetUnavailableAsync(driverId);
        return Ok();
    }
}

public record SetAvailableRequest(string DriverName);
```

- [ ] **Step 6: Write Program.cs**

`src/DriverService/Program.cs`:
```csharp
using DriverService.Grpc;
using DriverService.Infrastructure;
using Serilog;
using StackExchange.Redis;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.WithProperty("Service", "DriverService")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(builder.Configuration["Redis:ConnectionString"]!));
builder.Services.AddSingleton<RedisDriverRepository>();

builder.Services.AddGrpc();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("DriverService"))
        .AddAspNetCoreInstrumentation()
        .AddGrpcClientInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!)));

// Kestrel: HTTP/1.1 + HTTP/2 on same port — supports both REST and gRPC
builder.WebHost.ConfigureKestrel(o =>
    o.ListenAnyIP(5002, l => l.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2));

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.MapGrpcService<DriverGrpcService>();
app.MapControllers();
app.MapHealthChecks("/healthz");
app.Run();
```

- [ ] **Step 7: Write appsettings.json**

`src/DriverService/appsettings.json`:
```json
{
  "Redis": { "ConnectionString": "redis:6379" },
  "Otlp": { "Endpoint": "http://jaeger:4317" },
  "Serilog": { "MinimumLevel": { "Default": "Information" } }
}
```

- [ ] **Step 8: Write Dockerfile**

`src/DriverService/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5002

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/DriverService/DriverService.csproj", "src/DriverService/"]
COPY ["src/Shared/Contracts/Shared.Contracts.csproj", "src/Shared/Contracts/"]
RUN dotnet restore "src/DriverService/DriverService.csproj"
COPY . .
RUN dotnet build "src/DriverService/DriverService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/DriverService/DriverService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DriverService.dll"]
```

- [ ] **Step 9: Build to verify no errors**

```bash
dotnet build src/DriverService/DriverService.csproj
```
Expected: Build succeeded.

- [ ] **Step 10: Commit and merge**

```bash
git add src/DriverService/
git commit -m "feat: add Driver Service with Redis availability and gRPC server"
git checkout main
git merge --no-ff feature/driver-service -m "merge: driver service"
```

---

## Task 4: Booking Service — Domain & Infrastructure

**Files:**
- Create: `src/BookingService/BookingService.csproj`
- Create: `src/BookingService/Domain/Booking.cs`
- Create: `src/BookingService/Domain/BookingStatus.cs`
- Create: `src/BookingService/Queries/BookingDetailsReadModel.cs`
- Create: `src/BookingService/Saga/BookingSagaState.cs`
- Create: `src/BookingService/Infrastructure/BookingDbContext.cs`

- [ ] **Step 1: Create feature branch, project, and add packages**

```bash
git checkout -b feature/booking-domain
cd src/BookingService
dotnet new webapi -n BookingService -f net9.0
cd ../..
dotnet sln add src/BookingService/BookingService.csproj
cd src/BookingService
dotnet add package MediatR
dotnet add package MassTransit
dotnet add package MassTransit.RabbitMQ
dotnet add package MassTransit.EntityFrameworkCore
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Grpc.Net.Client
dotnet add package Grpc.Tools
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add reference ../../src/Shared/Contracts/Shared.Contracts.csproj
cd ../..
```

- [ ] **Step 2: Add proto reference to BookingService.csproj**

In `src/BookingService/BookingService.csproj`, add:
```xml
<ItemGroup>
  <Protobuf Include="../Shared/Contracts/driver.proto" GrpcServices="Client" />
</ItemGroup>
```

- [ ] **Step 3: Write domain types**

`src/BookingService/Domain/BookingStatus.cs`:
```csharp
namespace BookingService.Domain;

public enum BookingStatus { Pending, DriverAssigned, Confirmed, Cancelled }
```

`src/BookingService/Domain/Booking.cs`:
```csharp
namespace BookingService.Domain;

public class Booking
{
    public Guid Id { get; init; }
    public Guid PassengerId { get; init; }
    public string PickupLocation { get; init; } = string.Empty;
    public string DropoffLocation { get; init; } = string.Empty;
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; init; }
}
```

- [ ] **Step 4: Write the read model (denormalised query table)**

`src/BookingService/Queries/BookingDetailsReadModel.cs`:
```csharp
namespace BookingService.Queries;

// Separate read model — new query requirements never touch domain logic.
public class BookingDetailsReadModel
{
    public Guid BookingId { get; set; }
    public Guid PassengerId { get; set; }
    public string PickupLocation { get; set; } = string.Empty;
    public string DropoffLocation { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Guid? DriverId { get; set; }
    public string? DriverName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

- [ ] **Step 5: Write saga state entity**

`src/BookingService/Saga/BookingSagaState.cs`:
```csharp
using MassTransit;

namespace BookingService.Saga;

// Saga state is persisted to PostgreSQL — resumes automatically after service restart.
public class BookingSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }  // = BookingId
    public string CurrentState { get; set; } = string.Empty;
    public Guid PassengerId { get; set; }
    public string PickupLocation { get; set; } = string.Empty;
    public string DropoffLocation { get; set; } = string.Empty;
    public Guid? DriverId { get; set; }
    public string? DriverName { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

- [ ] **Step 6: Write BookingDbContext**

`src/BookingService/Infrastructure/BookingDbContext.cs`:
```csharp
using BookingService.Domain;
using BookingService.Queries;
using BookingService.Saga;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure;

public class BookingDbContext(DbContextOptions<BookingDbContext> options) : SagaDbContext(options)
{
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingDetailsReadModel> BookingDetails => Set<BookingDetailsReadModel>();
    public DbSet<BookingSagaState> BookingSagaStates => Set<BookingSagaState>();

    protected override IEnumerable<ISagaClassMap> Configurations
        => [new BookingSagaStateMap()];

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<BookingDetailsReadModel>().HasKey(x => x.BookingId);
    }
}

public class BookingSagaStateMap : SagaClassMap<BookingSagaState>
{
    protected override void Configure(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<BookingSagaState> entity,
        ModelBuilder model)
    {
        entity.Property(x => x.CurrentState).HasMaxLength(64);
    }
}
```

- [ ] **Step 7: Add IDesignTimeDbContextFactory (required for EF CLI before Program.cs exists)**

`src/BookingService/Infrastructure/BookingDbContextFactory.cs`:
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookingService.Infrastructure;

// Used only by EF CLI tools (dotnet ef migrations add).
// Not registered in DI — can be deleted after migrations are generated if preferred.
public class BookingDbContextFactory : IDesignTimeDbContextFactory<BookingDbContext>
{
    public BookingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseNpgsql("Host=localhost;Database=rideshare;Username=postgres;Password=postgres")
            .Options;
        return new BookingDbContext(options);
    }
}
```

- [ ] **Step 8: Add EF Core migration**

```bash
cd src/BookingService
dotnet ef migrations add InitialCreate --output-dir Infrastructure/Migrations
cd ../..
```
Expected: Migration files created under `Infrastructure/Migrations/`.

- [ ] **Step 8: Build to verify**

```bash
dotnet build src/BookingService/BookingService.csproj
```

- [ ] **Step 9: Commit and merge**

```bash
git add src/BookingService/
git commit -m "feat: add Booking Service domain, read model, and EF Core schema"
git checkout main
git merge --no-ff feature/booking-domain -m "merge: booking domain and infrastructure"
```

---

## Task 5: Booking Service — CQRS

**Files:**
- Create: `src/BookingService/Commands/CreateBookingCommand.cs`
- Create: `src/BookingService/Commands/CreateBookingCommandHandler.cs`
- Create: `src/BookingService/Queries/GetBookingByIdQuery.cs`
- Create: `src/BookingService/Queries/GetBookingByIdQueryHandler.cs`
- Test: `tests/BookingService.UnitTests/Commands/CreateBookingCommandHandlerTests.cs`
- Test: `tests/BookingService.UnitTests/Queries/GetBookingByIdQueryHandlerTests.cs`

- [ ] **Step 1: Create feature branch and unit test project**

```bash
git checkout -b feature/booking-cqrs
cd tests/BookingService.UnitTests
dotnet new xunit -n BookingService.UnitTests -f net9.0
cd ../..
dotnet sln add tests/BookingService.UnitTests/BookingService.UnitTests.csproj
cd tests/BookingService.UnitTests
dotnet add package Moq
dotnet add reference ../../src/BookingService/BookingService.csproj
cd ../..
```

- [ ] **Step 2: Write failing test for CreateBookingCommandHandler**

`tests/BookingService.UnitTests/Commands/CreateBookingCommandHandlerTests.cs`:
```csharp
using BookingService.Commands;
using BookingService.Domain;
using BookingService.Infrastructure;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using Shared.Contracts;
using Xunit;

namespace BookingService.UnitTests.Commands;

public class CreateBookingCommandHandlerTests
{
    [Fact]
    public async Task Handle_PublishesBookingRequestedEvent()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var publishEndpoint = new Mock<IPublishEndpoint>();

        var handler = new CreateBookingCommandHandler(db, publishEndpoint.Object);
        var command = new CreateBookingCommand(
            Guid.NewGuid(), "123 Main St", "456 Elm St");

        var bookingId = await handler.Handle(command, CancellationToken.None);

        publishEndpoint.Verify(x =>
            x.Publish(It.Is<IBookingRequested>(e =>
                e.BookingId == bookingId &&
                e.PickupLocation == "123 Main St"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
```

- [ ] **Step 3: Run test — expect FAIL**

```bash
dotnet test tests/BookingService.UnitTests/ --filter "CreateBookingCommandHandlerTests"
```
Expected: Compile error — `CreateBookingCommand` not yet defined.

- [ ] **Step 4: Write command and handler**

`src/BookingService/Commands/CreateBookingCommand.cs`:
```csharp
using MediatR;

namespace BookingService.Commands;

public record CreateBookingCommand(
    Guid PassengerId,
    string PickupLocation,
    string DropoffLocation) : IRequest<Guid>;
```

`src/BookingService/Commands/CreateBookingCommandHandler.cs`:
```csharp
using BookingService.Domain;
using BookingService.Infrastructure;
using MassTransit;
using MediatR;
using Shared.Contracts;

namespace BookingService.Commands;

public class CreateBookingCommandHandler(
    BookingDbContext db,
    IPublishEndpoint publishEndpoint) : IRequestHandler<CreateBookingCommand, Guid>
{
    public async Task<Guid> Handle(CreateBookingCommand cmd, CancellationToken ct)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            PassengerId = cmd.PassengerId,
            PickupLocation = cmd.PickupLocation,
            DropoffLocation = cmd.DropoffLocation,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);

        await publishEndpoint.Publish<IBookingRequested>(new
        {
            BookingId = booking.Id,
            booking.PassengerId,
            booking.PickupLocation,
            booking.DropoffLocation
        }, ct);

        return booking.Id;
    }
}
```

- [ ] **Step 5: Run test — expect PASS**

```bash
dotnet test tests/BookingService.UnitTests/ --filter "CreateBookingCommandHandlerTests"
```

- [ ] **Step 6: Write failing test for query handler**

`tests/BookingService.UnitTests/Queries/GetBookingByIdQueryHandlerTests.cs`:
```csharp
using BookingService.Infrastructure;
using BookingService.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookingService.UnitTests.Queries;

public class GetBookingByIdQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsReadModel_WhenExists()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var bookingId = Guid.NewGuid();
        db.BookingDetails.Add(new BookingDetailsReadModel
        {
            BookingId = bookingId,
            Status = "Confirmed",
            PickupLocation = "A",
            DropoffLocation = "B"
        });
        await db.SaveChangesAsync();

        var handler = new GetBookingByIdQueryHandler(db);
        var result = await handler.Handle(new GetBookingByIdQuery(bookingId), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Confirmed", result!.Status);
    }

    [Fact]
    public async Task Handle_ReturnsNull_WhenNotFound()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var handler = new GetBookingByIdQueryHandler(db);

        var result = await handler.Handle(
            new GetBookingByIdQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(result);
    }
}
```

- [ ] **Step 7: Run test — expect FAIL**

```bash
dotnet test tests/BookingService.UnitTests/ --filter "GetBookingByIdQueryHandlerTests"
```

- [ ] **Step 8: Write query and handler**

`src/BookingService/Queries/GetBookingByIdQuery.cs`:
```csharp
using MediatR;

namespace BookingService.Queries;

public record GetBookingByIdQuery(Guid BookingId) : IRequest<BookingDetailsReadModel?>;
```

`src/BookingService/Queries/GetBookingByIdQueryHandler.cs`:
```csharp
using BookingService.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Queries;

public class GetBookingByIdQueryHandler(BookingDbContext db)
    : IRequestHandler<GetBookingByIdQuery, BookingDetailsReadModel?>
{
    public Task<BookingDetailsReadModel?> Handle(
        GetBookingByIdQuery query, CancellationToken ct)
        => db.BookingDetails.FirstOrDefaultAsync(x => x.BookingId == query.BookingId, ct);
}
```

- [ ] **Step 9: Run all unit tests — expect PASS**

```bash
dotnet test tests/BookingService.UnitTests/
```

- [ ] **Step 10: Commit and merge**

```bash
git add src/BookingService/ tests/BookingService.UnitTests/
git commit -m "feat: add CQRS commands and queries with unit tests"
git checkout main
git merge --no-ff feature/booking-cqrs -m "merge: booking CQRS with unit tests"
```

---

## Task 6: Booking Service — Saga

**Files:**
- Create: `src/BookingService/Saga/BookingSaga.cs`
- Create: `src/BookingService/Infrastructure/DriverServiceGrpcClient.cs`
- Modify: `src/BookingService/Infrastructure/BookingDbContext.cs` (no change needed — already registered in DI)
- Test: `tests/BookingService.UnitTests/Saga/BookingSagaTests.cs`

- [ ] **Step 1: Create feature branch and write failing saga tests**

```bash
git checkout -b feature/booking-saga
```

`tests/BookingService.UnitTests/Saga/BookingSagaTests.cs`:
```csharp
using BookingService.Infrastructure;
using BookingService.Saga;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Contracts;
using Xunit;

namespace BookingService.UnitTests.Saga;

public class BookingSagaTests
{
    private static IServiceProvider BuildServices(IDriverServiceGrpcClient grpcClient)
    {
        var services = new ServiceCollection();
        services.AddDbContext<BookingDbContext>(o =>
            o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddSingleton(grpcClient);
        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddSagaStateMachine<BookingSaga, BookingSagaState>()
               .InMemoryRepository();
        });
        return services.BuildServiceProvider(true);
    }

    [Fact]
    public async Task BookingRequested_WhenDriverFound_SagaMovesToConfirmed()
    {
        var bookingId = Guid.NewGuid();
        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        grpcClient.Setup(x => x.FindAvailableDriverAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((Guid.NewGuid(), "Jane Driver"));

        await using var provider = BuildServices(grpcClient.Object);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish<IBookingRequested>(new
        {
            BookingId = bookingId,
            PassengerId = Guid.NewGuid(),
            PickupLocation = "A",
            DropoffLocation = "B"
        });

        var sagaHarness = harness.GetSagaStateMachineHarness<BookingSaga, BookingSagaState>();
        Assert.True(await sagaHarness.Created.Any(x => x.CorrelationId == bookingId));
        var instance = sagaHarness.Created.Contains(bookingId);
        Assert.Equal("Confirmed", instance?.CurrentState);

        await harness.Stop();
    }

    [Fact]
    public async Task BookingRequested_WhenNoDriver_SagaMovesToCancelled()
    {
        var bookingId = Guid.NewGuid();
        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        grpcClient.Setup(x => x.FindAvailableDriverAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((Guid?)null);

        await using var provider = BuildServices(grpcClient.Object);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish<IBookingRequested>(new
        {
            BookingId = bookingId,
            PassengerId = Guid.NewGuid(),
            PickupLocation = "A",
            DropoffLocation = "B"
        });

        var sagaHarness = harness.GetSagaStateMachineHarness<BookingSaga, BookingSagaState>();
        Assert.True(await sagaHarness.Created.Any(x => x.CorrelationId == bookingId));
        var instance = sagaHarness.Created.Contains(bookingId);
        Assert.Equal("Cancelled", instance?.CurrentState);

        await harness.Stop();
    }
}
```

Add MassTransit test harness package:
```bash
cd tests/BookingService.UnitTests
dotnet add package MassTransit.Testing
cd ../..
```

- [ ] **Step 2: Run tests — expect FAIL (saga not yet implemented)**

```bash
dotnet test tests/BookingService.UnitTests/ --filter "BookingSagaTests"
```

- [ ] **Step 3: Write IDriverServiceGrpcClient interface**

`src/BookingService/Infrastructure/DriverServiceGrpcClient.cs`:
```csharp
using Grpc.Net.Client;
using Shared.Contracts.Grpc;

namespace BookingService.Infrastructure;

public interface IDriverServiceGrpcClient
{
    // Returns (DriverId, DriverName) or null if none available
    Task<(Guid DriverId, string DriverName)?> FindAvailableDriverAsync(
        string bookingId, string pickupLocation);
}

public class DriverServiceGrpcClient(IConfiguration config) : IDriverServiceGrpcClient
{
    public async Task<(Guid DriverId, string DriverName)?> FindAvailableDriverAsync(
        string bookingId, string pickupLocation)
    {
        using var channel = GrpcChannel.ForAddress(config["DriverService:GrpcUrl"]!);
        var client = new Shared.Contracts.Grpc.DriverService.DriverServiceClient(channel);
        var response = await client.FindAvailableDriverAsync(new FindDriverRequest
        {
            BookingId = bookingId,
            PickupLocation = pickupLocation
        });

        if (!response.DriverFound) return null;
        return (Guid.Parse(response.DriverId), response.DriverName);
    }
}
```

- [ ] **Step 4: Write the Booking Saga state machine**

`src/BookingService/Saga/BookingSaga.cs`:
```csharp
using BookingService.Infrastructure;
using BookingService.Queries;
using MassTransit;
using Shared.Contracts;

namespace BookingService.Saga;

public class BookingSaga : MassTransitStateMachine<BookingSagaState>
{
    public State Pending { get; private set; } = null!;
    public State DriverAssigned { get; private set; } = null!;
    public State Confirmed { get; private set; } = null!;
    public State Cancelled { get; private set; } = null!;

    public Event<IBookingRequested> BookingRequested { get; private set; } = null!;

    // BookingSaga is a singleton — DO NOT constructor-inject scoped services (e.g. DbContext).
    // Instead, resolve scoped services per-message using ctx.GetPayload<IServiceProvider>().
    // MassTransit creates a fresh DI scope per message, so the resolved DbContext is the same
    // instance used by the EF Core saga repository — both share one SaveChangesAsync call.
    public BookingSaga(IDriverServiceGrpcClient driverClient)
    {
        InstanceState(x => x.CurrentState);
        Event(() => BookingRequested, x => x.CorrelateById(ctx => ctx.Message.BookingId));

        Initially(
            When(BookingRequested)
                .Then(ctx =>
                {
                    ctx.Saga.PassengerId = ctx.Message.PassengerId;
                    ctx.Saga.PickupLocation = ctx.Message.PickupLocation;
                    ctx.Saga.DropoffLocation = ctx.Message.DropoffLocation;
                    ctx.Saga.CreatedAt = DateTime.UtcNow;
                })
                .TransitionTo(Pending)
                .ThenAsync(async ctx =>
                {
                    // Resolve DbContext from the per-message DI scope — safe for scoped services
                    var db = ctx.GetPayload<IServiceProvider>()
                        .GetRequiredService<BookingDbContext>();

                    // Initialise read model row — same DbContext instance as saga repository
                    db.BookingDetails.Add(new BookingDetailsReadModel
                    {
                        BookingId = ctx.Saga.CorrelationId,
                        PassengerId = ctx.Saga.PassengerId,
                        PickupLocation = ctx.Saga.PickupLocation,
                        DropoffLocation = ctx.Saga.DropoffLocation,
                        Status = "Pending",
                        CreatedAt = ctx.Saga.CreatedAt,
                        UpdatedAt = ctx.Saga.CreatedAt
                    });

                    // gRPC call: synchronous, time-sensitive driver lookup
                    var driver = await driverClient.FindAvailableDriverAsync(
                        ctx.Saga.CorrelationId.ToString(),
                        ctx.Saga.PickupLocation);

                    var readModel = await db.BookingDetails.FindAsync(ctx.Saga.CorrelationId);

                    if (driver is not null)
                    {
                        ctx.Saga.DriverId = driver.Value.DriverId;
                        ctx.Saga.DriverName = driver.Value.DriverName;

                        // Read model updated in same transaction as saga state —
                        // MassTransit's EF saga repository calls SaveChangesAsync after this activity
                        readModel!.DriverId = driver.Value.DriverId;
                        readModel.DriverName = driver.Value.DriverName;
                        readModel.Status = "Confirmed";
                        readModel.UpdatedAt = DateTime.UtcNow;

                        // Fan-out: both Billing and Notification react independently
                        await ctx.Publish<IBookingConfirmedEvent>(new
                        {
                            BookingId = ctx.Saga.CorrelationId,
                            ctx.Saga.PassengerId,
                            DriverId = ctx.Saga.DriverId!.Value,
                            DriverName = ctx.Saga.DriverName!,
                            ctx.Saga.PickupLocation,
                            ctx.Saga.DropoffLocation
                        });
                        await ctx.TransitionToState(Confirmed);
                    }
                    else
                    {
                        readModel!.Status = "Cancelled";
                        readModel.UpdatedAt = DateTime.UtcNow;

                        await ctx.Publish<IBookingCancelledEvent>(new
                        {
                            BookingId = ctx.Saga.CorrelationId,
                            ctx.Saga.PassengerId,
                            Reason = "No drivers available"
                        });
                        await ctx.TransitionToState(Cancelled);
                    }
                }));
    }
}
```


- [ ] **Step 5: Run saga tests — expect PASS**

```bash
dotnet test tests/BookingService.UnitTests/ --filter "BookingSagaTests"
```

- [ ] **Step 6: Run all unit tests — expect PASS**

```bash
dotnet test tests/BookingService.UnitTests/
```

- [ ] **Step 7: Commit and merge**

```bash
git add src/BookingService/ tests/BookingService.UnitTests/
git commit -m "feat: add Booking Saga state machine with gRPC client and unit tests"
git checkout main
git merge --no-ff feature/booking-saga -m "merge: booking saga"
```

---

## Task 7: Booking Service — API & Program.cs

**Files:**
- Create: `src/BookingService/Controllers/BookingsController.cs`
- Create: `src/BookingService/Program.cs`
- Create: `src/BookingService/appsettings.json`
- Create: `src/BookingService/Dockerfile`

- [ ] **Step 1: Create feature branch and write BookingsController**

```bash
git checkout -b feature/booking-api
```

`src/BookingService/Controllers/BookingsController.cs`:
```csharp
using BookingService.Commands;
using BookingService.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req)
    {
        var bookingId = await mediator.Send(
            new CreateBookingCommand(req.PassengerId, req.PickupLocation, req.DropoffLocation));
        return Accepted(new { bookingId });
    }

    [HttpGet("{bookingId:guid}")]
    public async Task<IActionResult> GetById(Guid bookingId)
    {
        var result = await mediator.Send(new GetBookingByIdQuery(bookingId));
        return result is null ? NotFound() : Ok(result);
    }
}

public record CreateBookingRequest(Guid PassengerId, string PickupLocation, string DropoffLocation);
```

- [ ] **Step 2: Write Program.cs**

`src/BookingService/Program.cs`:
```csharp
using BookingService.Infrastructure;
using BookingService.Saga;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Serilog;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.WithProperty("Service", "BookingService")
    .WriteTo.Console());

builder.Services.AddDbContext<BookingDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

builder.Services.AddScoped<IDriverServiceGrpcClient, DriverServiceGrpcClient>();

builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<BookingSaga, BookingSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.ExistingDbContext<BookingDbContext>();
            r.UsePostgres();
        });

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"], h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"]!);
            h.Password(builder.Configuration["RabbitMQ:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("BookingService"))
        .AddAspNetCoreInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!)));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!);

var app = builder.Build();

// Apply EF Core migrations on startup — no manual step needed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    await db.Database.MigrateAsync();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.MapHealthChecks("/healthz");
app.Run();
```

- [ ] **Step 3: Write appsettings.json**

`src/BookingService/appsettings.json`:
```json
{
  "ConnectionStrings": { "Postgres": "Host=postgres;Database=rideshare;Username=postgres;Password=postgres" },
  "RabbitMQ": { "Host": "rabbitmq", "Username": "guest", "Password": "guest" },
  "DriverService": { "GrpcUrl": "http://driver-service:5002" },
  "Otlp": { "Endpoint": "http://jaeger:4317" },
  "Serilog": { "MinimumLevel": { "Default": "Information" } }
}
```

- [ ] **Step 4: Write Dockerfile (same pattern as DriverService)**

`src/BookingService/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/BookingService/BookingService.csproj", "src/BookingService/"]
COPY ["src/Shared/Contracts/Shared.Contracts.csproj", "src/Shared/Contracts/"]
RUN dotnet restore "src/BookingService/BookingService.csproj"
COPY . .
RUN dotnet build "src/BookingService/BookingService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/BookingService/BookingService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BookingService.dll"]
```

- [ ] **Step 5: Build to verify**

```bash
dotnet build src/BookingService/BookingService.csproj
```

- [ ] **Step 6: Commit and merge**

```bash
git add src/BookingService/
git commit -m "feat: add Booking Service API and full wiring"
git checkout main
git merge --no-ff feature/booking-api -m "merge: booking API and Program.cs"
```

---

## Task 8: Notification & Billing Services

**Files:**
- Create: all files under `src/NotificationService/` and `src/BillingService/`

- [ ] **Step 1: Create feature branch and both projects**

```bash
git checkout -b feature/notification-billing
cd src/NotificationService
dotnet new webapi -n NotificationService -f net9.0
cd ../BillingService
dotnet new webapi -n BillingService -f net9.0
cd ../..
dotnet sln add src/NotificationService/NotificationService.csproj
dotnet sln add src/BillingService/BillingService.csproj

cd src/NotificationService
dotnet add package MassTransit
dotnet add package MassTransit.RabbitMQ
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add reference ../../src/Shared/Contracts/Shared.Contracts.csproj
cd ../BillingService
dotnet add package MassTransit
dotnet add package MassTransit.RabbitMQ
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add reference ../../src/Shared/Contracts/Shared.Contracts.csproj
cd ../..
```

- [ ] **Step 2: Write Notification consumers**

`src/NotificationService/Consumers/BookingConfirmedConsumer.cs`:
```csharp
using MassTransit;
using Shared.Contracts;

namespace NotificationService.Consumers;

// Fan-out: reacts independently to the same event as BillingService
public class BookingConfirmedConsumer(ILogger<BookingConfirmedConsumer> logger)
    : IConsumer<IBookingConfirmedEvent>
{
    public Task Consume(ConsumeContext<IBookingConfirmedEvent> context)
    {
        logger.LogInformation(
            "NOTIFICATION — Booking {BookingId}: Driver {DriverName} is on the way! " +
            "Pickup: {Pickup}",
            context.Message.BookingId,
            context.Message.DriverName,
            context.Message.PickupLocation);
        return Task.CompletedTask;
    }
}
```

`src/NotificationService/Consumers/BookingCancelledConsumer.cs`:
```csharp
using MassTransit;
using Shared.Contracts;

namespace NotificationService.Consumers;

public class BookingCancelledConsumer(ILogger<BookingCancelledConsumer> logger)
    : IConsumer<IBookingCancelledEvent>
{
    public Task Consume(ConsumeContext<IBookingCancelledEvent> context)
    {
        logger.LogInformation(
            "NOTIFICATION — Booking {BookingId}: {Reason}. We're sorry for the inconvenience.",
            context.Message.BookingId,
            context.Message.Reason);
        return Task.CompletedTask;
    }
}
```

- [ ] **Step 3: Write Notification Program.cs**

`src/NotificationService/Program.cs`:
```csharp
using MassTransit;
using NotificationService.Consumers;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.WithProperty("Service", "NotificationService")
    .WriteTo.Console());

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<BookingConfirmedConsumer>();
    x.AddConsumer<BookingCancelledConsumer>();
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"], h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"]!);
            h.Password(builder.Configuration["RabbitMQ:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("NotificationService"))
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!)));

builder.Services.AddHealthChecks();

var app = builder.Build();
app.MapHealthChecks("/healthz");
app.Run();
```

- [ ] **Step 4: Write Billing consumer**

`src/BillingService/Consumers/BookingConfirmedConsumer.cs`:
```csharp
using MassTransit;
using Shared.Contracts;

namespace BillingService.Consumers;

// Billing only consumes confirmed events — no charge was made on cancellation,
// so no reversal is needed.
public class BookingConfirmedConsumer(ILogger<BookingConfirmedConsumer> logger)
    : IConsumer<IBookingConfirmedEvent>
{
    public Task Consume(ConsumeContext<IBookingConfirmedEvent> context)
    {
        logger.LogInformation(
            "BILLING — Booking {BookingId}: Fare charged to passenger {PassengerId}. " +
            "Amount: $12.50 (estimated)",
            context.Message.BookingId,
            context.Message.PassengerId);
        return Task.CompletedTask;
    }
}
```

- [ ] **Step 5: Write Billing Program.cs**

`src/BillingService/Program.cs`:
```csharp
using BillingService.Consumers;
using MassTransit;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.WithProperty("Service", "BillingService")
    .WriteTo.Console());

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<BookingConfirmedConsumer>();
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"], h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"]!);
            h.Password(builder.Configuration["RabbitMQ:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("BillingService"))
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!)));

builder.Services.AddHealthChecks();

var app = builder.Build();
app.MapHealthChecks("/healthz");
app.Run();
```

- [ ] **Step 6: Write appsettings.json for both services**

`src/NotificationService/appsettings.json` and `src/BillingService/appsettings.json`:
```json
{
  "RabbitMQ": { "Host": "rabbitmq", "Username": "guest", "Password": "guest" },
  "Otlp": { "Endpoint": "http://jaeger:4317" },
  "Serilog": { "MinimumLevel": { "Default": "Information" } }
}
```

- [ ] **Step 7: Write Dockerfiles for both (same pattern as DriverService)**

Expose port 5003 for Notification, 5004 for Billing.

- [ ] **Step 8: Build both**

```bash
dotnet build src/NotificationService/NotificationService.csproj
dotnet build src/BillingService/BillingService.csproj
```

- [ ] **Step 9: Commit and merge**

```bash
git add src/NotificationService/ src/BillingService/
git commit -m "feat: add Notification and Billing consumers"
git checkout main
git merge --no-ff feature/notification-billing -m "merge: notification and billing services"
```

---

## Task 9: API Gateway

**Files:**
- Create: `src/ApiGateway/ApiGateway.csproj`
- Create: `src/ApiGateway/Program.cs`
- Create: `src/ApiGateway/appsettings.json`
- Create: `src/ApiGateway/Middleware/JwtValidationMiddleware.cs`
- Create: `src/ApiGateway/Dockerfile`

- [ ] **Step 1: Create feature branch, project, and add packages**

```bash
git checkout -b feature/api-gateway
cd src/ApiGateway
dotnet new web -n ApiGateway -f net9.0
cd ../..
dotnet sln add src/ApiGateway/ApiGateway.csproj
cd src/ApiGateway
dotnet add package Yarp.ReverseProxy
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Console
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
cd ../..
```

- [ ] **Step 2: Write JWT middleware**

`src/ApiGateway/Middleware/JwtValidationMiddleware.cs`:
```csharp
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ApiGateway.Middleware;

public class JwtValidationMiddleware(RequestDelegate next, IConfiguration config)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Skip health checks
        if (context.Request.Path.StartsWithSegments("/healthz"))
        {
            await next(context);
            return;
        }

        var token = context.Request.Headers.Authorization
            .FirstOrDefault()?.Replace("Bearer ", "");

        if (string.IsNullOrEmpty(token))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Missing token");
            return;
        }

        try
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!));
            new JwtSecurityTokenHandler().ValidateToken(token,
                new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    IssuerSigningKey = key
                }, out _);
        }
        catch
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Invalid token");
            return;
        }

        await next(context);
    }
}
```

- [ ] **Step 3: Write Program.cs**

`src/ApiGateway/Program.cs`:
```csharp
using ApiGateway.Middleware;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.WithProperty("Service", "ApiGateway")
    .WriteTo.Console());

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHealthChecks();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("ApiGateway"))
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(o => o.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!)));

var app = builder.Build();
app.UseMiddleware<JwtValidationMiddleware>();
app.MapReverseProxy();
app.MapHealthChecks("/healthz");
app.Run();
```

- [ ] **Step 4: Write appsettings.json with YARP routes**

`src/ApiGateway/appsettings.json`:
```json
{
  "Jwt": {
    "SigningKey": "rideshare-demo-super-secret-signing-key-32chars"
  },
  "Otlp": { "Endpoint": "http://jaeger:4317" },
  "Serilog": { "MinimumLevel": { "Default": "Information" } },
  "ReverseProxy": {
    "Routes": {
      "bookings-route": {
        "ClusterId": "booking-cluster",
        "Match": { "Path": "/api/bookings/{**catch-all}" }
      },
      "drivers-route": {
        "ClusterId": "driver-cluster",
        "Match": { "Path": "/api/drivers/{**catch-all}" }
      }
    },
    "Clusters": {
      "booking-cluster": {
        "Destinations": {
          "booking-service": { "Address": "http://booking-service:5001/" }
        }
      },
      "driver-cluster": {
        "Destinations": {
          "driver-service": { "Address": "http://driver-service:5002/" }
        }
      }
    }
  }
}
```

- [ ] **Step 5: Write Dockerfile (expose 5000)**

`src/ApiGateway/Dockerfile` — same pattern as other services, expose 5000.

- [ ] **Step 6: Build to verify**

```bash
dotnet build src/ApiGateway/ApiGateway.csproj
```

- [ ] **Step 7: Commit and merge**

```bash
git add src/ApiGateway/
git commit -m "feat: add API Gateway with YARP routing and JWT validation"
git checkout main
git merge --no-ff feature/api-gateway -m "merge: API gateway"
```

---

## Task 10: Docker Compose

**Files:**
- Create: `docker-compose.yml`

- [ ] **Step 1: Create feature branch and write docker-compose.yml**

```bash
git checkout -b feature/docker-compose
```

`docker-compose.yml`:
```yaml
version: "3.9"

services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: rideshare
    ports: ["5432:5432"]
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      retries: 10

  redis:
    image: redis:7-alpine
    ports: ["6379:6379"]
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 5s
      retries: 10

  rabbitmq:
    image: rabbitmq:3-management
    ports:
      - "5672:5672"
      - "15672:15672"
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      retries: 10

  jaeger:
    image: jaegertracing/all-in-one:latest
    ports:
      - "16686:16686"   # UI
      - "4317:4317"     # OTLP gRPC ingest
    environment:
      COLLECTOR_OTLP_ENABLED: "true"

  driver-service:
    build:
      context: .
      dockerfile: src/DriverService/Dockerfile
    ports: ["5002:5002"]
    environment:
      Redis__ConnectionString: "redis:6379"
      Otlp__Endpoint: "http://jaeger:4317"
    depends_on:
      redis:
        condition: service_healthy
      jaeger:
        condition: service_started
    healthcheck:
      test: ["CMD-SHELL", "curl -f http://localhost:5002/healthz || exit 1"]
      interval: 10s
      retries: 5

  booking-service:
    build:
      context: .
      dockerfile: src/BookingService/Dockerfile
    ports: ["5001:5001"]
    environment:
      ConnectionStrings__Postgres: "Host=postgres;Database=rideshare;Username=postgres;Password=postgres"
      RabbitMQ__Host: "rabbitmq"
      RabbitMQ__Username: "guest"
      RabbitMQ__Password: "guest"
      DriverService__GrpcUrl: "http://driver-service:5002"
      Otlp__Endpoint: "http://jaeger:4317"
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      driver-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD-SHELL", "curl -f http://localhost:5001/healthz || exit 1"]
      interval: 10s
      retries: 5

  notification-service:
    build:
      context: .
      dockerfile: src/NotificationService/Dockerfile
    ports: ["5003:5003"]
    environment:
      RabbitMQ__Host: "rabbitmq"
      RabbitMQ__Username: "guest"
      RabbitMQ__Password: "guest"
      Otlp__Endpoint: "http://jaeger:4317"
    depends_on:
      rabbitmq:
        condition: service_healthy

  billing-service:
    build:
      context: .
      dockerfile: src/BillingService/Dockerfile
    ports: ["5004:5004"]
    environment:
      RabbitMQ__Host: "rabbitmq"
      RabbitMQ__Username: "guest"
      RabbitMQ__Password: "guest"
      Otlp__Endpoint: "http://jaeger:4317"
    depends_on:
      rabbitmq:
        condition: service_healthy

  api-gateway:
    build:
      context: .
      dockerfile: src/ApiGateway/Dockerfile
    ports: ["5000:5000"]
    environment:
      Jwt__SigningKey: "rideshare-demo-super-secret-signing-key-32chars"
      Otlp__Endpoint: "http://jaeger:4317"
    depends_on:
      booking-service:
        condition: service_healthy
      driver-service:
        condition: service_healthy
```

- [ ] **Step 2: Build all images to verify**

```bash
docker compose build
```
Expected: All images build successfully.

- [ ] **Step 3: Commit and merge**

```bash
git add docker-compose.yml
git commit -m "feat: add Docker Compose for full local stack"
git checkout main
git merge --no-ff feature/docker-compose -m "merge: docker compose"
```

---

## Task 11: Integration Tests

**Files:**
- Create: `tests/BookingService.IntegrationTests/BookingService.IntegrationTests.csproj`
- Create: `tests/BookingService.IntegrationTests/BookingIntegrationTests.cs`

- [ ] **Step 1: Create feature branch and integration test project**

```bash
git checkout -b feature/integration-tests
cd tests/BookingService.IntegrationTests
dotnet new xunit -n BookingService.IntegrationTests -f net9.0
cd ../..
dotnet sln add tests/BookingService.IntegrationTests/BookingService.IntegrationTests.csproj
cd tests/BookingService.IntegrationTests
dotnet add package Testcontainers.PostgreSql
dotnet add package MassTransit.Testing
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Moq
dotnet add reference ../../src/BookingService/BookingService.csproj
cd ../..
```

- [ ] **Step 2: Write integration tests**

`tests/BookingService.IntegrationTests/BookingIntegrationTests.cs`:
```csharp
using BookingService.Commands;
using BookingService.Infrastructure;
using BookingService.Queries;
using BookingService.Saga;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Contracts;
using Testcontainers.PostgreSql;
using Xunit;

namespace BookingService.IntegrationTests;

// TestContainers spins up a real PostgreSQL — no database mocks
public class BookingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();
    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    private IServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddDbContext<BookingDbContext>(o =>
            o.UseNpgsql(_postgres.GetConnectionString()));
        services.AddLogging();

        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        grpcClient.Setup(x => x.FindAvailableDriverAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((Guid.NewGuid(), "Test Driver"));
        services.AddSingleton(grpcClient.Object);

        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddSagaStateMachine<BookingSaga, BookingSagaState>()
               .EntityFrameworkRepository(r =>
               {
                   r.ConcurrencyMode = ConcurrencyMode.Optimistic;
                   r.ExistingDbContext<BookingDbContext>();
                   r.UsePostgres();
               });
        });

        var provider = services.BuildServiceProvider(true);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        db.Database.Migrate();

        return provider;
    }

    [Fact]
    public async Task CreateBooking_PersistsSagaState_ToRealPostgres()
    {
        await using var provider = BuildServices();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var bookingId = Guid.NewGuid();
        await harness.Bus.Publish<IBookingRequested>(new
        {
            BookingId = bookingId,
            PassengerId = Guid.NewGuid(),
            PickupLocation = "Airport",
            DropoffLocation = "Hotel"
        });

        var sagaHarness = harness.GetSagaStateMachineHarness<BookingSaga, BookingSagaState>();
        Assert.True(await sagaHarness.Created.Any(x => x.CorrelationId == bookingId));

        // Verify saga state persisted to real PostgreSQL
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var state = await db.BookingSagaStates.FindAsync(bookingId);
        Assert.NotNull(state);
        Assert.Equal("Confirmed", state.CurrentState);

        await harness.Stop();
    }
}
```

- [ ] **Step 3: Run integration tests (requires Docker)**

```bash
dotnet test tests/BookingService.IntegrationTests/ -v normal
```
Expected: PASS (Docker must be running).

- [ ] **Step 4: Commit and merge**

```bash
git add tests/BookingService.IntegrationTests/
git commit -m "test: add integration tests with TestContainers PostgreSQL"
git checkout main
git merge --no-ff feature/integration-tests -m "merge: integration tests"
```

---

## Task 12: E2E Tests

**Files:**
- Create: `tests/E2E/E2E.csproj`
- Create: `tests/E2E/RideBookingE2ETests.cs`

- [ ] **Step 1: Create feature branch and E2E project**

```bash
git checkout -b feature/e2e-tests
cd tests/E2E
dotnet new xunit -n E2E -f net9.0
cd ../..
dotnet sln add tests/E2E/E2E.csproj
cd tests/E2E
dotnet add package Microsoft.Extensions.Http
cd ../..
```

- [ ] **Step 2: Write E2E test**

`tests/E2E/RideBookingE2ETests.cs`:
```csharp
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Xunit;

namespace E2E;

// Run against live stack: docker compose up
// Set env var E2E_BASE_URL=http://localhost:5000 before running
[Trait("Category", "E2E")]
public class RideBookingE2ETests
{
    private const string BaseUrl = "http://localhost:5000";
    private const string JwtKey = "rideshare-demo-super-secret-signing-key-32chars";

    private static string GenerateToken()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(expires: DateTime.UtcNow.AddHours(1), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task HappyPath_BookingConfirmed_EndToEnd()
    {
        var client = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GenerateToken());

        var response = await client.PostAsJsonAsync("/api/bookings", new
        {
            passengerId = Guid.NewGuid(),
            pickupLocation = "Airport Terminal 1",
            dropoffLocation = "City Centre Hotel"
        });

        Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<BookingAcceptedResponse>();
        Assert.NotEqual(Guid.Empty, body!.BookingId);

        // Poll for confirmation (saga is async)
        BookingStatusResponse? status = null;
        for (var i = 0; i < 10; i++)
        {
            await Task.Delay(500);
            var statusResponse = await client.GetAsync($"/api/bookings/{body.BookingId}");
            if (statusResponse.IsSuccessStatusCode)
            {
                status = await statusResponse.Content.ReadFromJsonAsync<BookingStatusResponse>();
                if (status?.Status is "Confirmed" or "Cancelled") break;
            }
        }

        Assert.Equal("Confirmed", status?.Status);
    }
}

record BookingAcceptedResponse(Guid BookingId);
record BookingStatusResponse(Guid BookingId, string Status, string? DriverName);
```

- [ ] **Step 3: Run E2E tests (stack must be up)**

```bash
docker compose up -d
dotnet test tests/E2E/ --filter "Category=E2E" -v normal
```
Expected: PASS.

- [ ] **Step 4: Commit and merge**

```bash
git add tests/E2E/
git commit -m "test: add E2E happy path test against live stack"
git checkout main
git merge --no-ff feature/e2e-tests -m "merge: E2E tests"
```

---

## Task 13: Kubernetes Manifests

**Files:** All files under `k8s/`

- [ ] **Step 1: Create feature branch and write namespace**

```bash
git checkout -b feature/k8s-manifests
```

`k8s/infrastructure/namespace.yaml`:
```yaml
apiVersion: v1
kind: Namespace
metadata:
  name: rideshare
```

- [ ] **Step 2: Write infrastructure manifests (Postgres, Redis, RabbitMQ, Jaeger)**

`k8s/infrastructure/postgres.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: postgres
  namespace: rideshare
spec:
  replicas: 1
  selector:
    matchLabels: { app: postgres }
  template:
    metadata:
      labels: { app: postgres }
    spec:
      containers:
      - name: postgres
        image: postgres:16
        env:
        - name: POSTGRES_PASSWORD
          valueFrom:
            secretKeyRef: { name: postgres-secret, key: password }
        ports: [{ containerPort: 5432 }]
---
apiVersion: v1
kind: Service
metadata:
  name: postgres
  namespace: rideshare
spec:
  selector: { app: postgres }
  ports: [{ port: 5432 }]
```

> Write similar patterns for `redis.yaml`, `rabbitmq.yaml`, and `jaeger.yaml` following the same structure.

- [ ] **Step 3: Write Booking Service manifests**

`k8s/booking-service/deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: booking-service
  namespace: rideshare
spec:
  replicas: 2
  selector:
    matchLabels: { app: booking-service }
  template:
    metadata:
      labels: { app: booking-service }
    spec:
      containers:
      - name: booking-service
        image: booking-service:latest
        ports: [{ containerPort: 5001 }]
        resources:
          requests: { cpu: "100m", memory: "128Mi" }
          limits: { cpu: "500m", memory: "256Mi" }
        livenessProbe:
          httpGet: { path: /healthz, port: 5001 }
          initialDelaySeconds: 30
        readinessProbe:
          httpGet: { path: /healthz, port: 5001 }
          initialDelaySeconds: 15
        envFrom:
        - configMapRef: { name: booking-service-config }
        - secretRef: { name: booking-service-secret }
```

`k8s/booking-service/hpa.yaml`:
```yaml
# Booking Service is the bottleneck — it handles commands, runs sagas, and makes gRPC calls.
# Other services scale passively through the message queue.
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: booking-service-hpa
  namespace: rideshare
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: booking-service
  minReplicas: 2
  maxReplicas: 10
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 70
```

`k8s/booking-service/configmap.yaml`:
```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: booking-service-config
  namespace: rideshare
data:
  RabbitMQ__Host: "rabbitmq"
  RabbitMQ__Username: "guest"
  DriverService__GrpcUrl: "http://driver-service:5002"
  Otlp__Endpoint: "http://jaeger:4317"
```

`k8s/booking-service/secret.yaml`:
```yaml
apiVersion: v1
kind: Secret
metadata:
  name: booking-service-secret
  namespace: rideshare
type: Opaque
stringData:
  ConnectionStrings__Postgres: "Host=postgres;Database=rideshare;Username=postgres;Password=postgres"
  RabbitMQ__Password: "guest"
```

> Write `service.yaml` (ClusterIP, port 5001) for Booking Service.
> Write similar manifests for DriverService, NotificationService, BillingService.
> Write API Gateway manifests with `LoadBalancer` service type.

- [ ] **Step 4: Commit and merge**

```bash
git add k8s/
git commit -m "feat: add Kubernetes manifests for all services"
git checkout main
git merge --no-ff feature/k8s-manifests -m "merge: Kubernetes manifests"
```

---

## Task 14: Demo Scripts

**Files:**
- Create: `demo.ps1`
- Create: `demo.sh`

- [ ] **Step 1: Create feature branch and write demo.ps1**

```bash
git checkout -b feature/demo-scripts
```

`demo.ps1`:
```powershell
$BASE = "http://localhost:5000"
$DRIVER_BASE = "http://localhost:5002"

# Generate a signed JWT token using the same key as appsettings.json
# This runs inline — no external tool needed
Add-Type -AssemblyName "System.Security"
$key = [System.Text.Encoding]::UTF8.GetBytes("rideshare-demo-super-secret-signing-key-32chars")
$header = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}')).TrimEnd('=').Replace('+','-').Replace('/','_')
$exp = [DateTimeOffset]::UtcNow.AddHours(1).ToUnixTimeSeconds()
$payload = [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes("{""exp"":$exp}")).TrimEnd('=').Replace('+','-').Replace('/','_')
$signingInput = "$header.$payload"
$hmac = New-Object System.Security.Cryptography.HMACSHA256
$hmac.Key = $key
$sig = [Convert]::ToBase64String($hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($signingInput))).TrimEnd('=').Replace('+','-').Replace('/','_')
$TOKEN = "$signingInput.$sig"

$HEADERS = @{ Authorization = "Bearer $TOKEN"; "Content-Type" = "application/json" }

Write-Host "`n=== RIDESHARE DEMO ===" -ForegroundColor Cyan

# --- Seed drivers ---
Write-Host "`n[1] Seeding 3 available drivers..." -ForegroundColor Yellow
$drivers = @(
    @{ id = [Guid]::NewGuid(); name = "Alice Smith" },
    @{ id = [Guid]::NewGuid(); name = "Bob Jones" },
    @{ id = [Guid]::NewGuid(); name = "Carol White" }
)
foreach ($d in $drivers) {
    Invoke-RestMethod -Method POST `
        -Uri "$DRIVER_BASE/api/drivers/$($d.id)/available" `
        -Body (@{ driverName = $d.name } | ConvertTo-Json) `
        -ContentType "application/json" | Out-Null
}
Write-Host "   Done. 3 drivers seeded." -ForegroundColor Green

# --- Happy path ---
Write-Host "`n[2] Booking a ride (happy path)..." -ForegroundColor Yellow
$body = @{ passengerId = [Guid]::NewGuid(); pickupLocation = "Airport Terminal 1"; dropoffLocation = "City Centre Hotel" } | ConvertTo-Json
$result = Invoke-RestMethod -Method POST -Uri "$BASE/api/bookings" -Headers $HEADERS -Body $body
$bookingId = $result.bookingId
Write-Host "   BookingId: $bookingId" -ForegroundColor Green

Write-Host "`n[3] Polling for confirmation..." -ForegroundColor Yellow
$status = $null
for ($i = 0; $i -lt 10; $i++) {
    Start-Sleep -Milliseconds 500
    try {
        $status = Invoke-RestMethod -Uri "$BASE/api/bookings/$bookingId" -Headers $HEADERS
        if ($status.status -in @("Confirmed", "Cancelled")) { break }
    } catch {}
}
Write-Host "   Status: $($status.status) — Driver: $($status.driverName)" -ForegroundColor Green
Write-Host "`n[4] View full trace in Jaeger:" -ForegroundColor Cyan
Write-Host "   http://localhost:16686" -ForegroundColor White

# --- Sad path ---
Write-Host "`n[5] Removing all drivers..." -ForegroundColor Yellow
foreach ($d in $drivers) {
    Invoke-RestMethod -Method DELETE -Uri "$DRIVER_BASE/api/drivers/$($d.id)/available" | Out-Null
}
Write-Host "   Done. No drivers available."

Write-Host "`n[6] Booking a ride (sad path — no drivers)..." -ForegroundColor Yellow
$body2 = @{ passengerId = [Guid]::NewGuid(); pickupLocation = "Suburbs"; dropoffLocation = "Downtown" } | ConvertTo-Json
$result2 = Invoke-RestMethod -Method POST -Uri "$BASE/api/bookings" -Headers $HEADERS -Body $body2
$bookingId2 = $result2.bookingId

Write-Host "`n[7] Polling for cancellation..." -ForegroundColor Yellow
$status2 = $null
for ($i = 0; $i -lt 10; $i++) {
    Start-Sleep -Milliseconds 500
    try {
        $status2 = Invoke-RestMethod -Uri "$BASE/api/bookings/$bookingId2" -Headers $HEADERS
        if ($status2.status -in @("Confirmed", "Cancelled")) { break }
    } catch {}
}
Write-Host "   Status: $($status2.status)" -ForegroundColor Red
Write-Host "`n=== DEMO COMPLETE ===" -ForegroundColor Cyan
Write-Host "Open Jaeger to see distributed traces: http://localhost:16686`n" -ForegroundColor White
```


- [ ] **Step 2: Write demo.sh**

`demo.sh`:
```bash
#!/usr/bin/env bash
set -e

BASE="http://localhost:5000"
DRIVER_BASE="http://localhost:5002"

# Generate JWT token using pure bash + openssl (no external tools needed)
KEY="rideshare-demo-super-secret-signing-key-32chars"
header=$(echo -n '{"alg":"HS256","typ":"JWT"}' | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
exp=$(( $(date +%s) + 3600 ))
payload=$(echo -n "{\"exp\":$exp}" | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
signing_input="$header.$payload"
sig=$(echo -n "$signing_input" | openssl dgst -sha256 -hmac "$KEY" -binary | base64 | tr -d '=' | tr '+/' '-_' | tr -d '\n')
TOKEN="$signing_input.$sig"

echo ""
echo "=== RIDESHARE DEMO ==="

# --- Seed drivers ---
echo ""
echo "[1] Seeding 3 available drivers..."
D1=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
D2=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
D3=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D1/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Alice Smith"}' > /dev/null
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D2/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Bob Jones"}' > /dev/null
curl -sf -X POST "$DRIVER_BASE/api/drivers/$D3/available" \
  -H "Content-Type: application/json" -d '{"driverName":"Carol White"}' > /dev/null
echo "   Done. 3 drivers seeded."

# --- Happy path ---
echo ""
echo "[2] Booking a ride (happy path)..."
PASSENGER=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
RESPONSE=$(curl -sf -X POST "$BASE/api/bookings" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"passengerId\":\"$PASSENGER\",\"pickupLocation\":\"Airport Terminal 1\",\"dropoffLocation\":\"City Centre Hotel\"}")
BOOKING_ID=$(echo "$RESPONSE" | jq -r '.bookingId')
echo "   BookingId: $BOOKING_ID"

echo ""
echo "[3] Polling for confirmation..."
STATUS=""
for i in $(seq 1 10); do
  sleep 0.5
  RESULT=$(curl -sf "$BASE/api/bookings/$BOOKING_ID" \
    -H "Authorization: Bearer $TOKEN" 2>/dev/null || echo '{}')
  STATUS=$(echo "$RESULT" | jq -r '.status // empty')
  DRIVER=$(echo "$RESULT" | jq -r '.driverName // empty')
  if [[ "$STATUS" == "Confirmed" || "$STATUS" == "Cancelled" ]]; then break; fi
done
echo "   Status: $STATUS — Driver: $DRIVER"

echo ""
echo "[4] View full trace in Jaeger:"
echo "   http://localhost:16686"

# --- Sad path ---
echo ""
echo "[5] Removing all drivers..."
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D1/available" > /dev/null
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D2/available" > /dev/null
curl -sf -X DELETE "$DRIVER_BASE/api/drivers/$D3/available" > /dev/null
echo "   Done. No drivers available."

echo ""
echo "[6] Booking a ride (sad path — no drivers)..."
PASSENGER2=$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)
RESPONSE2=$(curl -sf -X POST "$BASE/api/bookings" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"passengerId\":\"$PASSENGER2\",\"pickupLocation\":\"Suburbs\",\"dropoffLocation\":\"Downtown\"}")
BOOKING_ID2=$(echo "$RESPONSE2" | jq -r '.bookingId')

echo ""
echo "[7] Polling for cancellation..."
STATUS2=""
for i in $(seq 1 10); do
  sleep 0.5
  RESULT2=$(curl -sf "$BASE/api/bookings/$BOOKING_ID2" \
    -H "Authorization: Bearer $TOKEN" 2>/dev/null || echo '{}')
  STATUS2=$(echo "$RESULT2" | jq -r '.status // empty')
  if [[ "$STATUS2" == "Confirmed" || "$STATUS2" == "Cancelled" ]]; then break; fi
done
echo "   Status: $STATUS2"

echo ""
echo "=== DEMO COMPLETE ==="
echo "Open Jaeger to see distributed traces: http://localhost:16686"
echo ""
```

Mark executable:
```bash
chmod +x demo.sh
```

- [ ] **Step 3: Smoke test the full stack**

```bash
docker compose up -d
# Wait ~30 seconds for all services to be healthy
./demo.ps1   # Windows
# or
./demo.sh    # Linux/Mac
```
Expected: Happy path shows `Confirmed`, sad path shows `Cancelled`, Jaeger URL printed.

- [ ] **Step 4: Commit and merge**

```bash
git add demo.ps1 demo.sh
git commit -m "feat: add demo scripts for happy and sad path flows"
git checkout main
git merge --no-ff feature/demo-scripts -m "merge: demo scripts"
```

---

## Task 15: Final Verification

- [ ] **Step 1: Run full test suite**

```bash
dotnet test
```
Expected: All unit and integration tests PASS.

- [ ] **Step 2: Run full stack end-to-end**

```bash
docker compose up -d
./demo.ps1
```
Expected: Happy path Confirmed, sad path Cancelled, Jaeger traces visible.

- [ ] **Step 3: Final commit (on main)**

```bash
git status  # verify on main branch, no docs/ files
git add .
git commit -m "chore: final verification pass"
```

---

## Quick Reference: Run Commands

```bash
# Start everything
docker compose up

# Run unit tests only (no Docker needed)
dotnet test tests/BookingService.UnitTests/

# Run integration tests (Docker needed)
dotnet test tests/BookingService.IntegrationTests/

# Run E2E tests (full stack must be up)
dotnet test tests/E2E/ --filter "Category=E2E"

# Run the demo
./demo.ps1      # Windows
./demo.sh       # Linux/Mac

# View traces
open http://localhost:16686   # Jaeger

# View RabbitMQ queues
open http://localhost:15672   # guest/guest
```
