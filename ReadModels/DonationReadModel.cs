namespace DonationEventSourcing.ReadModels;

/// <summary>
/// Postgres read model - optimized for complex queries and search
/// </summary>
public class DonationReadModel
{
	public Guid Id { get; set; }
	public string DonorName { get; set; } = string.Empty;
	public string? DonorEmail { get; set; }
	public decimal Amount { get; set; }
	public string DonationType { get; set; } = string.Empty; // "OneTime", "Monthly"
	public string? Comment { get; set; }
	public string? CommentType { get; set; }
	public string? DedicatedTo { get; set; }
	public bool IsSpecial { get; set; }
	public bool IsCancelled { get; set; }
	public string? CancellationReason { get; set; }
	public string? ExternalTransactionId { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime? CancelledAt { get; set; }
	public long LastEventVersion { get; set; }

	// For full-text search
	public string SearchText { get; set; } = string.Empty;
}