using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>The provider didn't take the request as it was; another form of it may do.</summary>
internal sealed class ModelRefusalException(int status) : CrawlstoneException(ModelFailures.OfStatus(status).Error);
