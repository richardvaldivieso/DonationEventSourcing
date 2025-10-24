namespace DonationEventSourcing.Domain;

using DonationEventSourcing.Events;

public record DonationState
{
	public Guid Id { get; init; }
	public string DonorName { get; init; } = string.Empty;
	public string? DonorEmail { get; init; }
	public decimal Amount { get; init; }
	public string DonationType { get; init; } = string.Empty;
	public string? Comment { get; init; }
	public string? CommentType { get; init; }
	public string? DedicatedTo { get; init; }
	public bool IsSpecial { get; init; }
	public bool IsCancelled { get; init; }
	public string? CancellationReason { get; init; }
	public DateTime CreatedAt { get; init; }
	public DateTime? CancelledAt { get; init; }
	public int CurrentVersion { get; init; }

	// Apply an event to get the next state
	public DonationState Apply( object eventData )
	{
		return eventData switch
		{
			DonationCreated created => this with
			{
				Id = created.DonationId,
				DonorName = created.DonorName ?? string.Empty,
				DonorEmail = created.DonorEmail,
				Amount = created.Amount,
				DonationType = created.Type.ToString(),
				CreatedAt = created.OccurredAt,
				CurrentVersion = (int)created.Version
			},

			CommentAdded comment => this with
			{
				Comment = comment.Comment,
				CommentType = comment.CommentType.ToString(),
				DedicatedTo = comment.DedicatedTo,
				CurrentVersion = (int)comment.Version
			},

			DonationMadeSpecial special => this with
			{
				IsSpecial = true,
				CurrentVersion = (int)special.Version
			},

			DonationCancelled cancelled => this with
			{
				IsCancelled = true,
				CancellationReason = cancelled.Reason,
				CancelledAt = cancelled.OccurredAt,
				CurrentVersion = (int)cancelled.Version
			},

			_ => this
		};
	}
}