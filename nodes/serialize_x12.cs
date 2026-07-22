/// <summary>
/// Build ANSI ASC X12 interchange wire text from a structured document
/// (typically the output of ParseX12, or hand-built), using the document's
/// delimiter fields (or the "*"/">"/"~" X12 defaults when empty) as the
/// actual separator characters written. Wraps indice.Edi's EdiTextWriter.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class SerializeX12Node
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded SerializeEdiRequest for this invocation.</param>
    public static SerializeEdiResult SerializeX12(IAxiomContext ax, SerializeEdiRequest input)
    {
        ax.Log().Info("SerializeX12 handling");
        return EdiHelper.Serialize(input.Document, "X12");
    }
}
