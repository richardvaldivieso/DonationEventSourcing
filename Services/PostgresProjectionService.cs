using static StackExchange.Redis.Role;

namespace DonationEventSourcing.Services;

using DonationEventSourcing.Events;
using DonationEventSourcing.ReadModels;
using DonationEventSourcing.Services.Interfaces;
using Marten;

public class PostgresProjectionService : IProjectionService
{
	private readonly IDocumentStore _store;

	public PostgresProjectionService( IDocumentStore store )
	{
		_store = store;
	}

	public async Task ProjectAsync( DonationEvent domainEvent, CancellationToken cancellationToken = default )
	{
		cancellationToken.ThrowIfCancellationRequested();

		await using var session = _store.LightweightSession();

		var readModel = await session.LoadAsync<DonationReadModel>( domainEvent.DonationId, cancellationToken )
					   ?? new DonationReadModel { Id = domainEvent.DonationId };

		ApplyEvent( readModel, domainEvent );

		session.Store( readModel );
		await session.SaveChangesAsync( cancellationToken );
	}

	private void ApplyEvent( DonationReadModel model, DonationEvent domainEvent )
	{
		model.LastEventVersion = domainEvent.Version;

		switch ( domainEvent )
		{
			case DonationCreated created:
				model.DonorName = created.DonorName;
				model.DonorEmail = created.DonorEmail;
				model.Amount = created.Amount;
				model.DonationType = created.Type.ToString();
				model.ExternalTransactionId = created.ExternalTransactionId;
				model.CreatedAt = created.OccurredAt;
				model.SearchText = $"{created.DonorName} {created.DonorEmail}".ToLower();
				break;

			case CommentAdded commentAdded:
				model.Comment = commentAdded.Comment;
				model.CommentType = commentAdded.CommentType.ToString();
				model.DedicatedTo = commentAdded.DedicatedTo;
				model.SearchText += $" {commentAdded.Comment} {commentAdded.DedicatedTo}".ToLower();
				break;

			case DonationMadeSpecial:
				model.IsSpecial = true;
				break;

			case DonationCancelled cancelled:
				model.IsCancelled = true;
				model.CancellationReason = cancelled.Reason;
				model.CancelledAt = cancelled.OccurredAt;
				break;
		}
	}

	public async Task<bool> HealthCheckAsync( CancellationToken cancellationToken = default )
	{
		try
		{
			cancellationToken.ThrowIfCancellationRequested();

			await using var session = _store.QuerySession();
			await session.Query<DonationReadModel>().Take( 1 ).ToListAsync( cancellationToken );
			return true;
		}
		catch
		{
			return false;
		}
	}
}