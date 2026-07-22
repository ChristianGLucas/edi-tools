/// <summary>
/// Parse UN/EDIFACT interchange text into a structured document: every
/// segment in wire order with its elements/components, plus the exact
/// delimiter set this document uses. Delimiters are read from the
/// document's own UNA service-string advice segment when present, or the
/// EDIFACT defaults when UNA is absent. Wraps indice.Edi's EdiTextReader.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class ParseEdifactNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded ParseEdiRequest for this invocation.</param>
    public static ParseEdiResult ParseEdifact(IAxiomContext ax, ParseEdiRequest input)
    {
        ax.Log().Info("ParseEdifact handling");
        return EdiHelper.Parse(input.Text, "EDIFACT");
    }
}
