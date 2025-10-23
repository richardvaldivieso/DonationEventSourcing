namespace DonationEventSourcing.Events;

public record DonationUpdated : DonationEvent
{
	public decimal? NewAmount { get; init; }
	public DonationType? NewType { get; init; }
	public string UpdatedBy { get; init; } = string.Empty;
}