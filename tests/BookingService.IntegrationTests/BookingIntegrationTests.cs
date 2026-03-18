using BookingService.Infrastructure;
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
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16")
        .Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();
    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    private ServiceProvider BuildServices()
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
