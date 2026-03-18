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
