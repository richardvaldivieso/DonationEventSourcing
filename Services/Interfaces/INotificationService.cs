namespace DonationEventSourcing.Services.Interfaces;

using DonationEventSourcing.Events;

/// <summary>
/// Service for real-time notifications (SSE, WebSockets, etc.)
/// </summary>
public interface INotificationService
{
	Task NotifyAsync( DonationEvent domainEvent, CancellationToken cancellationToken = default );
	IAsyncEnumerable<string> StreamEventsAsync( int? hours = null, CancellationToken cancellationToken = default );
}