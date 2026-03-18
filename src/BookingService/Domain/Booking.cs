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
