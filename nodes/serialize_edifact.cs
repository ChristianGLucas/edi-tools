/// <summary>
/// Build UN/EDIFACT interchange wire text from a structured document
/// (typically the output of ParseEdifact, or hand-built). Always emits a
/// leading UNA service-string advice segment reflecting the document's
/// delimiters. Wraps indice.Edi's EdiTextWriter.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class SerializeEdifactNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded SerializeEdiRequest for this invocation.</param>
    public static SerializeEdiResult SerializeEdifact(IAxiomContext ax, SerializeEdiRequest input)
    {
        ax.Log().Info("SerializeEdifact handling");
        return EdiHelper.Serialize(input.Document, "EDIFACT");
    }
}
