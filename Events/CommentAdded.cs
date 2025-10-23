namespace DonationEventSourcing.Events;

public record CommentAdded : DonationEvent
{
	public string Comment { get; init; } = string.Empty;
	public CommentType CommentType { get; init; }
	public string? DedicatedTo { get; init; }
}