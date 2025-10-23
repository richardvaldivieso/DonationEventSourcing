namespace DonationEventSourcing.Events;

public record DonationCreated : DonationEvent
{
	public string DonorName { get; init; } = string.Empty;
	public string DonorEmail { get; init; } = string.Empty;
	public decimal Amount { get; init; }
	public DonationType Type { get; init; } // OneTime or Monthly
	public string? ExternalTransactionId { get; init; } // external system transaction ID
}
