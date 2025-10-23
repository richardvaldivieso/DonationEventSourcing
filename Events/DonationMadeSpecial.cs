namespace DonationEventSourcing.Events;

public record DonationMadeSpecial : DonationEvent
{
	public string MarkedBy { get; init; } = string.Empty;
	public string? Notes { get; init; }
}