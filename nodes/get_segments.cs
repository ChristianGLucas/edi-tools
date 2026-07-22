/// <summary>
/// Filter an already-parsed EdiDocument's segments down to those whose tag
/// exactly matches (case-sensitive), in original wire order.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class GetSegmentsNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded GetSegmentsRequest for this invocation.</param>
    public static GetSegmentsResult GetSegments(IAxiomContext ax, GetSegmentsRequest input)
    {
        ax.Log().Info("GetSegments handling");

        if (input.Document is null || input.Document.Segments.Count == 0)
            return new GetSegmentsResult { Ok = false, ErrorCode = "INVALID_ARGUMENT", ErrorMessage = "document has no segments" };
        if (string.IsNullOrEmpty(input.Tag))
            return new GetSegmentsResult { Ok = false, ErrorCode = "INVALID_ARGUMENT", ErrorMessage = "tag is empty" };

        var result = new GetSegmentsResult { Ok = true };
        foreach (var seg in input.Document.Segments)
        {
            if (seg.Tag == input.Tag)
                result.Segments.Add(seg);
        }
        result.Count = result.Segments.Count;
        return result;
    }
}
