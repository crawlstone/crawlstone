using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Extraction.Models;

// The provider didn't take the request as it was; another form of it may do
internal sealed class ModelRefusalException(int status) : CrawlstoneException(ModelFailures.OfStatus(status).Error);
