using System.Collections.Generic;
using System.Linq;
using InterPage.Library.Models;

namespace InterPage.Library.Helpers;

public static class LinkAnnotationBuilder
{
    public static IReadOnlyList<LinkAnchorAnnotation> Build(
        IEnumerable<SentenceLinkView> links, int documentId)
    {
        var result = new List<LinkAnchorAnnotation>();
        var seen = new HashSet<int>();

        foreach (var link in links)
        {
            if (link.FromDocumentId == documentId && seen.Add(link.FromSentenceId))
            {
                result.Add(new LinkAnchorAnnotation
                {
                    SentenceId = link.FromSentenceId,
                    PageNumber = link.FromPageNumber,
                    Text = link.FromText
                });
            }

            if (link.ToDocumentId == documentId && seen.Add(link.ToSentenceId))
            {
                result.Add(new LinkAnchorAnnotation
                {
                    SentenceId = link.ToSentenceId,
                    PageNumber = link.ToPageNumber,
                    Text = link.ToText
                });
            }
        }

        return result;
    }
}
