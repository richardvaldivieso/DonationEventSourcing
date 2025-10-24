namespace DonationEventSourcing.Events;

public abstract record DonationEvent
{
	public Guid DonationId { get; init; }
	public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
	public long Version { get; init; }
	public string? DonorName { get; init; }
}