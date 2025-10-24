namespace DonationEventSourcing.Services;

using DonationEventSourcing.Events;
using DonationEventSourcing.Services.Interfaces;
using JasperFx.Events;
using Marten;
using System.Text.Json;
using System.Threading.Channels;

public class SseNotificationService : INotificationService
{
	private readonly Channel<DonationEvent> _channel;
	private readonly IDocumentStore _store;
	private readonly int _replayThrottleMs; //in case I want this go slow. 

	public SseNotificationService(IDocumentStore store, IConfiguration configuration )
	{
		_store = store;
		_channel = Channel.CreateUnbounded<DonationEvent>( new UnboundedChannelOptions
		{
			SingleReader = false,
			SingleWriter = false
		} );
		_replayThrottleMs = configuration.GetValue<int>( "SseReplayThrottleMs", 1000 ); ;
	}

	public async Task NotifyAsync( DonationEvent domainEvent, CancellationToken cancellationToken = default )
	{
		cancellationToken.ThrowIfCancellationRequested();
		await _channel.Writer.WriteAsync( domainEvent, cancellationToken );
	}

	public async IAsyncEnumerable<string> StreamEventsAsync(
			int? hours = null,
		   [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default )
	{
		// Send connection message
		yield return "data: {\"type\":\"connected\",\"message\":\"SSE stream started\"}\n\n";

		// Replay recent events from event store
		await using ( var session = _store.QuerySession() )
		{

			IQueryable<IEvent> query = session.Events.QueryAllRawEvents();

			// Apply time filter if hours provided
			if ( hours.HasValue )
			{
				var cutoffTime = DateTime.UtcNow.AddHours( -hours.Value );
				query = query.Where( e => e.Timestamp > cutoffTime );
			}

			var recentEvents = await session.Events
				.QueryAllRawEvents()
				.OrderByDescending( e => e.Timestamp )
				.Take( 50 )
				.ToListAsync( cancellationToken );

			foreach ( var evt in recentEvents.AsEnumerable().Reverse() )
			{
				cancellationToken.ThrowIfCancellationRequested();
				var json = JsonSerializer.Serialize( evt.Data, new JsonSerializerOptions
				{
					PropertyNamingPolicy = JsonNamingPolicy.CamelCase
				} );

				yield return $"data: {json}\n\n";

				// Add delay between historical events (for demo effect)
				if ( _replayThrottleMs > 0 )
				{
					await Task.Delay( _replayThrottleMs, cancellationToken );
				}
			}
		}

		// Send separator
		yield return "data: {\"type\":\"live\",\"message\":\"Now streaming live events\"}\n\n";

		// Now stream live events
		await foreach ( var evt in _channel.Reader.ReadAllAsync( cancellationToken ) )
		{
			var json = JsonSerializer.Serialize( evt, new JsonSerializerOptions
			{
				PropertyNamingPolicy = JsonNamingPolicy.CamelCase
			} );

			yield return $"data: {json}\n\n";
		}
	}
}