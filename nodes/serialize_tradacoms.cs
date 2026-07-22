/// <summary>
/// Build TRADACOMS interchange wire text from a structured document
/// (typically the output of ParseTradacoms, or hand-built), using the
/// document's delimiter fields (or the TRADACOMS dialect defaults when
/// empty). Wraps indice.Edi's EdiTextWriter.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class SerializeTradacomsNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded SerializeEdiRequest for this invocation.</param>
    public static SerializeEdiResult SerializeTradacoms(IAxiomContext ax, SerializeEdiRequest input)
    {
        ax.Log().Info("SerializeTradacoms handling");
        return EdiHelper.Serialize(input.Document, "TRADACOMS");
    }
}
