namespace DonationEventSourcing.Generators;

public record ExternalDonationEvent
{
	public string EventType { get; init; } = string.Empty; // "donation.created", "donation.cancelled", etc.
	public string TransactionId { get; init; } = string.Empty; // External system's ID
	public DateTime Timestamp { get; init; }
	public ExternalDonationData Data { get; init; } = new();
}