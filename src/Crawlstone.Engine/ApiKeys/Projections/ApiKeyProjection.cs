using Crawlstone.Engine.ApiKeys.Events;
using JasperFx.Events;
using Marten.Events.Aggregation;

namespace Crawlstone.Engine.ApiKeys.Projections;

public sealed class ApiKeyProjection : SingleStreamProjection<ApiKey, Guid>
{
    public ApiKeyProjection()
    {
        IncludeType<ApiKeyIssued>();
        IncludeType<ApiKeyRenamed>();
        IncludeType<ApiKeyLimitChanged>();
        IncludeType<ApiKeyRotated>();
        IncludeType<ApiKeyRevoked>();
    }

    public override ApiKey? Evolve(ApiKey? snapshot, Guid id, IEvent e) =>
        e.Data switch
        {
            ApiKeyIssued issued => New(id, issued, e),

            ApiKeyRenamed renamed => snapshot! with
            {
                Name = renamed.NewName
            },

            ApiKeyLimitChanged changed => snapshot! with
            {
                RequestsPerMinute = changed.NewLimit
            },

            ApiKeyRotated rotated => Rotated(snapshot!, rotated),

            ApiKeyRevoked => snapshot! with
            {
                RevokedAt = e.Timestamp
            },

            _ => snapshot
        };

    private static ApiKey New(Guid id, ApiKeyIssued issued, IEvent e) =>
        new(
            Id: id,
            Name: issued.Name,
            Hash: issued.Hash,
            LastFour: issued.LastFour,
            PreviousHash: null,
            PreviousExpiresAt: null,
            RequestsPerMinute: issued.RequestsPerMinute,
            ExpiresAt: issued.ExpiresAt,
            RevokedAt: null,
            CreatedAt: e.Timestamp,
            CreatedBy: e.UserName);

    // One previous secret at most, so a second rotation ends the one before
    private static ApiKey Rotated(ApiKey key, ApiKeyRotated rotated) =>
        key with
        {
            Hash = rotated.Hash,
            LastFour = rotated.LastFour,
            PreviousHash = rotated.OldExpiresAt is null ? null : key.Hash,
            PreviousExpiresAt = rotated.OldExpiresAt
        };
}
