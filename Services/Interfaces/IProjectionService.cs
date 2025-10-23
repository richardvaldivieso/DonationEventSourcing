namespace DonationEventSourcing.Services.Interfaces;

using DonationEventSourcing.Events;

/// <summary>
/// Base interface for all projection services
/// </summary>
public interface IProjectionService
{
	Task ProjectAsync( DonationEvent domainEvent, CancellationToken cancellationToken = default );
	Task<bool> HealthCheckAsync( CancellationToken cancellationToken = default );
}