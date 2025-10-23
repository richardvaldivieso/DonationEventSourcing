namespace DonationEventSourcing.Services.Interfaces;

using DonationEventSourcing.Events;
using DonationEventSourcing.Generators;

/// <summary>
/// Translates external events into internal domain events
/// </summary>
public interface IEventTranslator
{
	/// <summary>
	/// Groups external events by transaction and converts to internal events
	/// </summary>
	IEnumerable<(Guid DonationId, List<DonationEvent> Events)> TranslateEvents(
		ExternalDonationEvent[] externalEvents );
}