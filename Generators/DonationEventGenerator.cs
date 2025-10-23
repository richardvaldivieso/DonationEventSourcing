namespace DonationEventSourcing.Generators;

public class DonationEventGenerator
{
	private static readonly Random _random = new();

	private static readonly string[] _firstNames =
	{
		"John", "Mary", "Michael", "Sarah", "David", "Lisa", "James", "Jennifer",
		"Robert", "Linda", "William", "Patricia", "Richard", "Barbara", "Joseph", "Elizabeth"
	};

	private static readonly string[] _lastNames =
	{
		"Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis",
		"Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Wilson", "Anderson", "Thomas"
	};

	private static readonly string[] _memoryDedications =
	{
		"my beloved grandmother", "my father", "my mother", "my grandfather",
		"my dear friend", "my mentor", "my aunt", "my uncle"
	};

	private static readonly string[] _honorDedications =
	{
		"my teacher", "my coach", "my pastor", "my neighbor",
		"the frontline workers", "our veterans", "my colleague"
	};

	private static readonly string[] _graduationMessages =
	{
		"Congratulations on your graduation!", "So proud of your achievement!",
		"Celebrating your success!", "Your hard work paid off!"
	};

	/// <summary>
	/// Generates simulated donation events from a 3rd party system. Like Salesforce for example
	/// </summary>
	/// <param name="count">Total number of donations to generate</param>
	/// <param name="commentPercentage">Percentage of donations with comments (0-100)</param>
	/// <param name="cancelledPercentage">Percentage of donations that get cancelled (0-100)</param>
	/// <returns>Array of external donation events in chronological order</returns>
	public static ExternalDonationEvent[] Generate(
		int count = 100,
		int commentPercentage = 10,
		int cancelledPercentage = 10 )
	{
		var events = new List<ExternalDonationEvent>();
		var baseTime = DateTime.UtcNow.AddHours( -24 ); // Start 24 hours ago

		for ( int i = 0; i < count; i++ )
		{
			var transactionId = $"txn_{Guid.NewGuid():N}";
			var timestamp = baseTime.AddMinutes( i * 2 ); // Space out events by 2 minutes. I think that would give me something similar

			// 1. Create the donation
			var donationCreatedEvent = GenerateDonationCreated( transactionId, timestamp );
			events.Add( donationCreatedEvent );

			// 2. Maybe add a comment (based on percentage)
			if ( _random.Next( 100 ) < commentPercentage )
			{
				var commentEvent = GenerateCommentAdded(
					transactionId,
					timestamp.AddSeconds( 30 ),
					donationCreatedEvent.Data.DonorName
				);
				events.Add( commentEvent );
			}

			// 3. Maybe mark as special (5% chance)
			if ( _random.Next( 100 ) < 5 )
			{
				var specialEvent = GenerateDonationMadeSpecial(
					transactionId,
					timestamp.AddMinutes( 5 )
				);
				events.Add( specialEvent );
			}

			// 4. Maybe cancel (based on percentage)
			if ( _random.Next( 100 ) < cancelledPercentage )
			{
				var cancelEvent = GenerateDonationCancelled(
					transactionId,
					timestamp.AddMinutes( 10 )
				);
				events.Add( cancelEvent );
			}
		}

		return events.OrderBy( e => e.Timestamp ).ToArray();
	}

	private static ExternalDonationEvent GenerateDonationCreated( string transactionId, DateTime timestamp )
	{
		var firstName = _firstNames[_random.Next( _firstNames.Length )];
		var lastName = _lastNames[_random.Next( _lastNames.Length )];
		var donorName = $"{firstName} {lastName}";

		var amounts = new[] { 18m, 36m, 50m, 100m, 180m, 250m, 500m, 1000m };
		var amount = amounts[_random.Next( amounts.Length )];

		var donationType = _random.Next( 100 ) < 30 ? "monthly" : "one-time"; // 30% monthly

		return new ExternalDonationEvent
		{
			EventType = "donation.created",
			TransactionId = transactionId,
			Timestamp = timestamp,
			Data = new ExternalDonationData
			{
				DonorName = donorName,
				DonorEmail = $"{firstName.ToLower()}.{lastName.ToLower()}@example.com",
				Amount = amount,
				DonationType = donationType
			}
		};
	}

	private static ExternalDonationEvent GenerateCommentAdded(
		string transactionId,
		DateTime timestamp,
		string donorName )
	{
		var commentTypes = new[] { "in_memory_of", "in_honor_of", "graduation", "general" };
		var commentType = commentTypes[_random.Next( commentTypes.Length )];

		string comment;
		string? dedicatedTo = null;

		switch ( commentType )
		{
			case "in_memory_of":
				dedicatedTo = _memoryDedications[_random.Next( _memoryDedications.Length )];
				comment = $"In loving memory of {dedicatedTo}";
				break;

			case "in_honor_of":
				dedicatedTo = _honorDedications[_random.Next( _honorDedications.Length )];
				comment = $"In honor of {dedicatedTo}";
				break;

			case "graduation":
				dedicatedTo = donorName.Split( ' ' )[0]; // Use first name
				comment = _graduationMessages[_random.Next( _graduationMessages.Length )];
				break;

			default:
				comment = "Thank you for the great work you do!";
				break;
		}

		return new ExternalDonationEvent
		{
			EventType = "donation.comment_added",
			TransactionId = transactionId,
			Timestamp = timestamp,
			Data = new ExternalDonationData
			{
				Comment = comment,
				CommentType = commentType,
				DedicatedTo = dedicatedTo
			}
		};
	}

	private static ExternalDonationEvent GenerateDonationMadeSpecial(
		string transactionId,
		DateTime timestamp )
	{
		return new ExternalDonationEvent
		{
			EventType = "donation.made_special",
			TransactionId = transactionId,
			Timestamp = timestamp,
			Data = new ExternalDonationData
			{
				IsSpecial = true
			}
		};
	}

	private static ExternalDonationEvent GenerateDonationCancelled(
		string transactionId,
		DateTime timestamp )
	{
		var reasons = new[]
		{
			"Duplicate transaction",
			"Requested by donor",
			"Payment failed",
			"Fraudulent activity detected"
		};

		return new ExternalDonationEvent
		{
			EventType = "donation.cancelled",
			TransactionId = transactionId,
			Timestamp = timestamp,
			Data = new ExternalDonationData
			{
				CancellationReason = reasons[_random.Next( reasons.Length )]
			}
		};
	}
}