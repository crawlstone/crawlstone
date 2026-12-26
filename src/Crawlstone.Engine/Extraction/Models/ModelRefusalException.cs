using Crawlstone.Engine.Common.Errors;
using Crawlstone.Engine.Extraction.Results;

namespace Crawlstone.Engine.Extraction.Models;

// The provider didn't take the request as it was; another form of it may do
internal sealed class ModelRefusalException(int status) : CrawlstoneException(ModelFailures.OfStatus(status).Error);
