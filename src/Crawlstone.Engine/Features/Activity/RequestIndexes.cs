using Marten;
using Marten.Schema;
using Weasel.Postgresql.Tables;

namespace Crawlstone.Engine.Features.Activity;

// One per filter, the start behind it to find the newest rows of a rare value; every request pays for each of them
internal static class RequestIndexes
{
    private const string Start = "mt_immutable_timestamptz(data ->> 'At')";

    extension(StoreOptions options)
    {
        public void IndexRequests()
        {
            var requests = options.Schema.For<RequestRecord>();

            // Alone for paging, the chart and the retention
            requests.Index(record => record.At);
            requests.Index([record => record.KeyId!, record => record.At]);
            requests.Index([record => record.Kind, record => record.At]);

            // Most requests succeed and have no error, and those the start finds as fast
            requests.Index(
                [record => record.Outcome, record => record.At],
                index => index.Predicate = "(data ->> 'Outcome')::integer <> 0");
            requests.Index(
                [record => record.ErrorCode!, record => record.At],
                index => index.Predicate = "data ->> 'ErrorCode' is not null");

            options.Policies.ForAllDocuments(IndexStarts);
        }
    }

    // An index in the database's own language finds no start of a text, and Marten has no expression for one that does
    private static void IndexStarts(DocumentMapping mapping)
    {
        if (mapping.DocumentType != typeof(RequestRecord)) return;

        mapping.Indexes.Add(IndexOn("host_start", "(data ->> 'Host') text_pattern_ops", Start));
        mapping.Indexes.Add(IndexOn("target_start", $"{RequestQueries.TargetStart} text_pattern_ops"));
    }

    private static IndexDefinition IndexOn(string name, params string[] columns) =>
        new($"mt_doc_requestrecord_idx_{name}")
        {
            Columns = columns
        };
}
