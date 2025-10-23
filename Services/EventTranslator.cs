namespace DonationEventSourcing.Services;

using DonationEventSourcing.Events;
using DonationEventSourcing.Generators;
using DonationEventSourcing.Services.Interfaces;

public class EventTranslator : IEventTranslator
{
	public IEnumerable<(Guid DonationId, List<DonationEvent> Events)> TranslateEvents(
		ExternalDonationEvent[] externalEvents )
	{
		// Group by transaction ID
		var grouped = externalEvents.GroupBy( e => e.TransactionId );

		foreach ( var group in grouped )
		{
			var donationId = Guid.CreateVersion7();
			var events = new List<DonationEvent>();
			long version = 1;

			foreach ( var externalEvent in group.OrderBy( e => e.Timestamp ) )
			{
				var domainEvent = TranslateSingleEvent( externalEvent, donationId, version );
				if ( domainEvent != null )
				{
					events.Add( domainEvent );
					version++;
				}
			}

			if ( events.Any() )
			{
				yield return (donationId, events);
			}
		}
	}

	private DonationEvent? TranslateSingleEvent(
		ExternalDonationEvent externalEvent,
		Guid donationId,
		long version )
	{
		return externalEvent.EventType switch
		{
			"donation.created" => new DonationCreated
			{
				DonationId = donationId,
				OccurredAt = externalEvent.Timestamp,
				Version = version,
				DonorName = externalEvent.Data.DonorName,
				DonorEmail = externalEvent.Data.DonorEmail,
				Amount = externalEvent.Data.Amount,
				Type = ParseDonationType( externalEvent.Data.DonationType ),
				ExternalTransactionId = externalEvent.TransactionId
			},

			"donation.comment_added" => new CommentAdded
			{
				DonationId = donationId,
				OccurredAt = externalEvent.Timestamp,
				Version = version,
				Comment = externalEvent.Data.Comment ?? "",
				CommentType = ParseCommentType( externalEvent.Data.CommentType ),
				DedicatedTo = externalEvent.Data.DedicatedTo
			},

			"donation.made_special" => new DonationMadeSpecial
			{
				DonationId = donationId,
				OccurredAt = externalEvent.Timestamp,
				Version = version,
				MarkedBy = "System" // Or extract from external event
			},

			"donation.cancelled" => new DonationCancelled
			{
				DonationId = donationId,
				OccurredAt = externalEvent.Timestamp,
				Version = version,
				Reason = externalEvent.Data.CancellationReason ?? "Unknown"
			},

			_ => null
		};
	}

	private DonationType ParseDonationType( string? type )
	{
		return type?.ToLower() switch
		{
			"monthly" => DonationType.Monthly,
			"quarterly" => DonationType.Quarterly,
			"annual" => DonationType.Annual,
			_ => DonationType.OneTime
		};
	}

	private CommentType ParseCommentType( string? type )
	{
		return type?.ToLower() switch
		{
			"in_memory_of" => CommentType.InMemoryOf,
			"in_honor_of" => CommentType.InHonorOf,
			"graduation" => CommentType.Graduation,
			"birthday" => CommentType.Birthday,
			"anniversary" => CommentType.Anniversary,
			"wedding" => CommentType.Wedding,
			_ => CommentType.General
		};
	}
}