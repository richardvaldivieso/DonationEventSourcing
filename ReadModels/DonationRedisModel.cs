namespace DonationEventSourcing.ReadModels;

/// <summary>
/// Redis read model - lightweight for fast access
/// Used for recent donations wall
/// </summary>
public class DonationRedisModel
{
	public string Id { get; set; } = string.Empty;
	public string DonorName { get; set; } = string.Empty;
	public decimal Amount { get; set; }
	public string DonationType { get; set; } = string.Empty;
	public string? Comment { get; set; }
	public bool IsSpecial { get; set; }
	public bool IsCancelled { get; set; }
	public DateTime CreatedAt { get; set; }
	public long LastEventVersion { get; set; }

	public Dictionary<string, string> ToRedisHash()
	{
		return new Dictionary<string, string>
		{
			["donor_name"] = DonorName,
			["amount"] = Amount.ToString( "F2" ),
			["donation_type"] = DonationType,
			["comment"] = Comment ?? "",
			["is_special"] = IsSpecial.ToString(),
			["is_cancelled"] = IsCancelled.ToString(),
			["created_at"] = CreatedAt.ToString( "O" ),
			["last_event_version"] = LastEventVersion.ToString()
		};
	}

	public static DonationRedisModel FromRedisHash( string id, Dictionary<string, string> hash )
	{
		return new DonationRedisModel
		{
			Id = id,
			DonorName = hash.GetValueOrDefault( "donor_name", "" ),
			Amount = decimal.Parse( hash.GetValueOrDefault( "amount", "0" ) ),
			DonationType = hash.GetValueOrDefault( "donation_type", "" ),
			Comment = hash.GetValueOrDefault( "comment" ),
			IsSpecial = bool.Parse( hash.GetValueOrDefault( "is_special", "false" ) ),
			IsCancelled = bool.Parse( hash.GetValueOrDefault( "is_cancelled", "false" ) ),
			CreatedAt = DateTime.Parse( hash.GetValueOrDefault( "created_at", DateTime.UtcNow.ToString( "O" ) ) ),
			LastEventVersion = long.Parse( hash.GetValueOrDefault( "last_event_version", "0" ) )
		};
	}
}