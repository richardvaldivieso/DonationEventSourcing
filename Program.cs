using DonationEventSourcing.Events;
using DonationEventSourcing.Generators;
using DonationEventSourcing.ReadModels;
using DonationEventSourcing.Services;
using DonationEventSourcing.Services.Interfaces;
using JasperFx;
using Marten;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder( args );

// Add Marten
builder.Services.AddMarten( options =>
{
	options.Connection( builder.Configuration.GetConnectionString( "Postgres" )! );
	options.AutoCreateSchemaObjects = AutoCreate.All;
} );

// Add Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(
	ConnectionMultiplexer.Connect( builder.Configuration.GetConnectionString( "Redis" )! ) );

// Add Services
builder.Services.AddSingleton<IEventTranslator, EventTranslator>();
builder.Services.AddSingleton<IProjectionService, RedisProjectionService>();
builder.Services.AddScoped<IProjectionService, PostgresProjectionService>();
builder.Services.AddSingleton<INotificationService, SseNotificationService>();

var app = builder.Build();

// Import endpoint with cancellation token
app.MapGet( "/api/donations/import", async (
	IEventTranslator translator,
	IEnumerable<IProjectionService> projections,
	INotificationService notificationService,
	IDocumentStore store,
	CancellationToken cancellationToken ) =>
{
	try
	{
		var externalEvents = DonationEventGenerator.Generate( 100, 10, 10 );
		var translatedEvents = translator.TranslateEvents( externalEvents );

		foreach ( var (donationId, events) in translatedEvents )
		{
			cancellationToken.ThrowIfCancellationRequested();

			// Save to Marten
			await using var session = store.LightweightSession();
			session.Events.StartStream<DonationEvent>( donationId, events.ToArray() );
			await session.SaveChangesAsync( cancellationToken );

			// Project to all read models
			foreach ( var evt in events )
			{
				cancellationToken.ThrowIfCancellationRequested();

				foreach ( var projection in projections )
				{
					await projection.ProjectAsync( evt, cancellationToken );
				}

				// Notify SSE clients
				await notificationService.NotifyAsync( evt, cancellationToken );
			}
		}

		return Results.Ok( new { imported = translatedEvents.Count() } );
	}
	catch ( OperationCanceledException )
	{
		return Results.Problem( "Import was cancelled", statusCode: 499 );
	}
} );

// SSE endpoint with proper cancellation handling
app.MapGet( "/api/donations/stream", async (
	INotificationService notificationService,
	HttpContext context,
	ILogger<Program> logger ) =>
{
	var cancellationToken = context.RequestAborted;

	context.Response.Headers["Content-Type"] = "text/event-stream";
	context.Response.Headers["Cache-Control"] = "no-cache";
	context.Response.Headers["Connection"] = "keep-alive";
	context.Response.Headers["X-Accel-Buffering"] = "no";

	try
	{
		logger.LogInformation( "SSE client connected from {RemoteIp}", context.Connection.RemoteIpAddress );

		await foreach ( var message in notificationService.StreamEventsAsync( cancellationToken ) )
		{
			await context.Response.WriteAsync( message, cancellationToken );
			await context.Response.Body.FlushAsync( cancellationToken );
		}

		logger.LogInformation( "SSE stream completed normally" );
	}
	catch ( OperationCanceledException )
	{
		logger.LogInformation( "SSE client disconnected" );
	}
	catch ( Exception ex )
	{
		logger.LogError( ex, "SSE streaming error" );
	}

	return Results.Empty;
} );

// Get recent donations from Redis
app.MapGet( "/api/donations/recent", async (
	IConnectionMultiplexer redis,
	CancellationToken cancellationToken ) =>
{
	var db = redis.GetDatabase();

	var recentKeys = await db.SortedSetRangeByRankAsync( "donations:recent", 0, -1, Order.Descending );

	var donations = new List<object>();
	foreach ( var key in recentKeys )
	{
		cancellationToken.ThrowIfCancellationRequested();

		var hash = await db.HashGetAllAsync( key.ToString() );
		if ( hash.Length > 0 )
		{
			var donation = hash.ToDictionary(
				h => h.Name.ToString(),
				h => h.Value.ToString()
			);
			donation["id"] = key.ToString().Replace( "donation:", "" );
			donations.Add( donation );
		}
	}

	return Results.Ok( donations );
} );

// Search donations in Postgres
app.MapGet( "/api/donations/search", async (
	string? query,
	IDocumentStore store,
	CancellationToken cancellationToken ) =>
{
	await using var session = store.QuerySession();

	var donations = string.IsNullOrWhiteSpace( query )
		? await session.Query<DonationReadModel>()
			.Where( d => !d.IsCancelled )
			.OrderByDescending( d => d.CreatedAt )
			.Take( 50 )
			.ToListAsync( cancellationToken )
		: await session.Query<DonationReadModel>()
			.Where( d => !d.IsCancelled && d.SearchText.Contains( query.ToLower() ) )
			.OrderByDescending( d => d.CreatedAt )
			.Take( 50 )
			.ToListAsync( cancellationToken );

	return Results.Ok( donations );
} );

// Get single donation from Postgres
app.MapGet( "/api/donations/postgres/{id:guid}", async (
	Guid id,
	IDocumentStore store,
	CancellationToken cancellationToken ) =>
{
	await using var session = store.QuerySession();
	var donation = await session.LoadAsync<DonationReadModel>( id, cancellationToken );

	return donation is not null
		? Results.Ok( donation )
		: Results.NotFound();
} );

// Get donation events from Marten
app.MapGet( "/api/donations/{id:guid}/events", async (
	Guid id,
	IDocumentStore store,
	CancellationToken cancellationToken ) =>
{
	await using var session = store.QuerySession();
	var events = await session.Events.FetchStreamAsync( id, token: cancellationToken );

	return Results.Ok( events.Select( e => new
	{
		e.Id,
		e.Version,
		e.Timestamp,
		EventType = e.Data.GetType().Name,
		Data = e.Data
	} ) );
} );

// Health check with cancellation
app.MapGet( "/api/health", async (
	IEnumerable<IProjectionService> projections,
	CancellationToken cancellationToken ) =>
{
	var results = new Dictionary<string, bool>();

	foreach ( var projection in projections )
	{
		cancellationToken.ThrowIfCancellationRequested();
		var isHealthy = await projection.HealthCheckAsync( cancellationToken );
		results[projection.GetType().Name] = isHealthy;
	}

	var allHealthy = results.All( r => r.Value );

	return allHealthy
		? Results.Ok( results )
		: Results.Json( results, statusCode: 503 );
} );

// Stats endpoint
app.MapGet( "/api/donations/stats", async (
	IConnectionMultiplexer redis,
	IDocumentStore store,
	CancellationToken cancellationToken ) =>
{
	var db = redis.GetDatabase();
	await using var session = store.QuerySession();

	var redisCount = await db.SortedSetLengthAsync( "donations:recent" );

	cancellationToken.ThrowIfCancellationRequested();

	var postgresCount = await session.Query<DonationReadModel>().CountAsync( cancellationToken );
	var cancelledCount = await session.Query<DonationReadModel>()
		.CountAsync( d => d.IsCancelled, cancellationToken );
	var specialCount = await session.Query<DonationReadModel>()
		.CountAsync( d => d.IsSpecial, cancellationToken );

	return Results.Ok( new
	{
		redis_donations = redisCount,
		postgres_total = postgresCount,
		postgres_active = postgresCount - cancelledCount,
		postgres_cancelled = cancelledCount,
		postgres_special = specialCount
	} );
} );

// Get single donation from Redis
app.MapGet( "/api/donations/redis/{id:guid}", async ( Guid id, IConnectionMultiplexer redis ) =>
{
	var db = redis.GetDatabase();
	var key = $"donation:{id}";

	var hash = await db.HashGetAllAsync( key );
	if ( hash.Length == 0 )
		return Results.NotFound();

	var donation = hash.ToDictionary(
		h => h.Name.ToString(),
		h => h.Value.ToString()
	);
	donation["id"] = id.ToString();

	return Results.Ok( donation );
} );

app.Run();