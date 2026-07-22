/// <summary>
/// Parse ANSI ASC X12 interchange text into a structured document: every
/// segment in wire order with its elements/components, plus the exact
/// delimiter set this document uses, read from the fixed byte positions of
/// its own ISA header segment (byte 3, byte 104, byte 105) rather than
/// assumed defaults. Wraps indice.Edi's EdiTextReader.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class ParseX12Node
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded ParseEdiRequest for this invocation.</param>
    public static ParseEdiResult ParseX12(IAxiomContext ax, ParseEdiRequest input)
    {
        ax.Log().Info("ParseX12 handling");
        return EdiHelper.Parse(input.Text, "X12");
    }
}
