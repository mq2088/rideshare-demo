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
