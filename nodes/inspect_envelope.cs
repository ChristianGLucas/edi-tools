/// <summary>
/// Extract interchange/group/message envelope metadata from an
/// already-parsed EdiDocument by reading its own header/trailer segments —
/// UNB/UNG/UNH for EDIFACT, ISA/GS/ST for X12, STX/BAT/MHD for TRADACOMS.
/// </summary>
using Axiom;
using Gen;

namespace Nodes;

public static class InspectEnvelopeNode
{
    /// <param name="ax">The AxiomContext: logging, secrets, reflection, mutation.</param>
    /// <param name="input">The decoded InspectEnvelopeRequest for this invocation.</param>
    public static EnvelopeInfo InspectEnvelope(IAxiomContext ax, InspectEnvelopeRequest input)
    {
        ax.Log().Info("InspectEnvelope handling");
        return EdiHelper.InspectEnvelope(input.Document);
    }
}
