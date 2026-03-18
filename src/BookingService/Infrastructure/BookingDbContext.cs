using BookingService.Domain;
using BookingService.Queries;
using BookingService.Saga;
using MassTransit;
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
