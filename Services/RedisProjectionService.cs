namespace DonationEventSourcing.Services;

using DonationEventSourcing.Events;
using DonationEventSourcing.Services.Interfaces;
using StackExchange.Redis;

public class RedisProjectionService : IProjectionService
{
	private readonly IConnectionMultiplexer _redis;
	private readonly IDatabase _db;

	public RedisProjectionService( IConnectionMultiplexer redis )
	{
		_redis = redis;
		_db = redis.GetDatabase();
	}

	public async Task ProjectAsync( DonationEvent domainEvent, CancellationToken cancellationToken = default )
	{
		// Check cancellation before starting work
		cancellationToken.ThrowIfCancellationRequested();

		var key = $"donation:{domainEvent.DonationId}";

		switch ( domainEvent )
		{
			case DonationCreated created:
				await HandleDonationCreatedAsync( key, created, cancellationToken );
				break;

			case CommentAdded commentAdded:
				await HandleCommentAddedAsync( key, commentAdded, cancellationToken );
				break;

			case DonationMadeSpecial madeSpecial:
				await HandleDonationMadeSpecialAsync( key, madeSpecial, cancellationToken );
				break;

			case DonationCancelled cancelled:
				await HandleDonationCancelledAsync( key, cancelled, cancellationToken );
				break;
		}

		// Check cancellation before version update
		cancellationToken.ThrowIfCancellationRequested();

		// Update version
		await _db.HashSetAsync( key, "last_event_version", domainEvent.Version );

		// Add to recent donations sorted set (only if not cancelled)
		if ( !await GetHashBoolAsync( key, "is_cancelled", cancellationToken:cancellationToken ) )
		{
			await _db.SortedSetAddAsync(
				"donations:recent",
				key,
				domainEvent.OccurredAt.Ticks );

			// Keep only last 100
			await _db.SortedSetRemoveRangeByRankAsync( "donations:recent", 0, -101 );
		}
	}

	private async Task<bool> GetHashBoolAsync( string key, string field, CancellationToken cancellationToken = default )
	{
		cancellationToken.ThrowIfCancellationRequested();

		var value = await _db.HashGetAsync( key, field );

		if ( value.IsNullOrEmpty )
			return false;

		return value.ToString().Equals( "true", StringComparison.OrdinalIgnoreCase );
	}

	private async Task HandleDonationCreatedAsync( string key, DonationCreated created, CancellationToken cancellationToken )
	{
		cancellationToken.ThrowIfCancellationRequested();

		var hash = new HashEntry[]
		{
			new("donor_name", created.DonorName),
			new("amount", created.Amount.ToString("F2")),
			new("donation_type", created.Type.ToString()),
			new("is_special", "false"),
			new("is_cancelled", "false"),
			new("created_at", created.OccurredAt.ToString("O"))
		};

		await _db.HashSetAsync( key, hash );
		await _db.KeyExpireAsync( key, TimeSpan.FromDays( 30 ) );
	}

	private async Task HandleCommentAddedAsync( string key, CommentAdded commentAdded, CancellationToken cancellationToken )
	{
		cancellationToken.ThrowIfCancellationRequested();
		await _db.HashSetAsync( key, "comment", commentAdded.Comment );
	}

	private async Task HandleDonationMadeSpecialAsync( string key, DonationMadeSpecial madeSpecial, CancellationToken cancellationToken )
	{
		cancellationToken.ThrowIfCancellationRequested();
		await _db.HashSetAsync( key, "is_special", "true" );
	}

	private async Task HandleDonationCancelledAsync( string key, DonationCancelled cancelled, CancellationToken cancellationToken )
	{
		cancellationToken.ThrowIfCancellationRequested();

		await _db.HashSetAsync( key, "is_cancelled", "true" );
		await _db.SortedSetRemoveAsync( "donations:recent", key );
	}

	public async Task<bool> HealthCheckAsync( CancellationToken cancellationToken = default )
	{
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			await _db.PingAsync();
			return true;
		}
		catch ( OperationCanceledException )
		{
			return false;
		}
		catch
		{
			return false;
		}
	}
}