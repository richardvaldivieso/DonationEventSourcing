namespace DonationEventSourcing.Generators;

public record ExternalDonationData
{
	// Core donation info
	public string DonorName { get; init; } = string.Empty;
	public string? DonorEmail { get; init; }
	public decimal Amount { get; init; }
	public string DonationType { get; init; } = string.Empty; // "one-time", "monthly"

	// Optional fields (may or may not be present depending on event type)
	public string? Comment { get; init; }
	public string? CommentType { get; init; } // "in_memory_of", "in_honor_of", "graduation"
	public string? DedicatedTo { get; init; }
	public string? CancellationReason { get; init; }
	public bool IsSpecial { get; init; }
}