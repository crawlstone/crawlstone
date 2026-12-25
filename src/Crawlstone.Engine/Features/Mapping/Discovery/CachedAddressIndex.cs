using Crawlstone.Engine.Features.Scraping.Caching;
using Marten;
using Marten.Schema;
using Weasel.Postgresql.Tables;

namespace Crawlstone.Engine.Features.Mapping.Discovery;

internal static class CachedAddressIndex
{
    // For `CachedAddresses`. Marten has no expression for a text in reverse, nor for finding its start
    public static void IndexCachedHosts(this StoreOptions options) => options.Policies.ForAllDocuments(IndexHosts);

    private static void IndexHosts(DocumentMapping mapping)
    {
        if (mapping.DocumentType != typeof(CachedPage)) return;

        var index = new IndexDefinition("mt_doc_cachedpage_idx_host")
        {
            Columns = [$"{CachedAddresses.Host} text_pattern_ops"]
        };

        mapping.Indexes.Add(index);
    }
}
