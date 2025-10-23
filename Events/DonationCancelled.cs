namespace DonationEventSourcing.Events;

public record DonationCancelled : DonationEvent
{
	public string Reason { get; init; } = string.Empty;
	public string? CancelledBy { get; init; } // User who cancelled
}