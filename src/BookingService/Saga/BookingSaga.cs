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
