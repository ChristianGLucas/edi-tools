/// <summary>
/// Parse TRADACOMS (UK retail EDI) interchange text into a structured
/// document: every segment in wire order with its elements/components.
/// TRADACOMS has no per-document delimiter declaration, so the dialect's
/// standard delimiters are always used. Wraps indice.Edi's EdiTextReader.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class ParseTradacomsNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded ParseEdiRequest for this invocation.</param>
    public static ParseEdiResult ParseTradacoms(IAxiomContext ax, ParseEdiRequest input)
    {
        ax.Log().Info("ParseTradacoms handling");
        return EdiHelper.Parse(input.Text, "TRADACOMS");
    }
}
