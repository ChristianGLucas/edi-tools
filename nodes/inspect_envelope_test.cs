using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class InspectEnvelopeTest
{
    [Fact]
    public void EdifactEnvelope_MatchesHandComputedHeaderValues()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = EdiFixtures.Edifact });
        var info = InspectEnvelopeNode.InspectEnvelope(ax, new InspectEnvelopeRequest { Document = parsed.Document });

        Assert.True(info.Ok);
        Assert.Equal("EDIFACT", info.Format);
        Assert.Equal("SENDERID", info.SenderId);
        Assert.Equal("RECEIVERID", info.ReceiverId);
        Assert.Equal("201005", info.Date);
        Assert.Equal("1000", info.Time);
        Assert.Equal("REF0001", info.ControlReference);
        Assert.Equal(1, info.GroupCount);
        Assert.Equal(1, info.DocumentCount);
        Assert.Equal(6, info.EnvelopeSegments.Count); // UNB, UNG, UNH, UNT, UNE, UNZ
    }

    [Fact]
    public void X12Envelope_MatchesHandComputedIsaFields()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = EdiFixtures.X12 });
        var info = InspectEnvelopeNode.InspectEnvelope(ax, new InspectEnvelopeRequest { Document = parsed.Document });

        Assert.True(info.Ok);
        Assert.Equal("X12", info.Format);
        Assert.Equal("SENDERID", info.SenderId);
        Assert.Equal("RECEIVERID", info.ReceiverId);
        Assert.Equal("201005", info.Date);
        Assert.Equal("1000", info.Time);
        Assert.Equal("000000001", info.ControlReference);
        Assert.Equal(1, info.GroupCount);
        Assert.Equal(1, info.DocumentCount);
        Assert.Equal(6, info.EnvelopeSegments.Count); // ISA, GS, ST, SE, GE, IEA
    }

    [Fact]
    public void TradacomsEnvelope_MatchesHandComputedStxFields()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = EdiFixtures.Tradacoms });
        var info = InspectEnvelopeNode.InspectEnvelope(ax, new InspectEnvelopeRequest { Document = parsed.Document });

        Assert.True(info.Ok);
        Assert.Equal("TRADACOMS", info.Format);
        Assert.Equal("SENDERID", info.SenderId);
        Assert.Equal("RECEIVERID", info.ReceiverId);
        Assert.Equal("REF0001", info.ControlReference);
        Assert.Equal(1, info.GroupCount);
        Assert.Equal(1, info.DocumentCount);
        Assert.Equal(6, info.EnvelopeSegments.Count); // STX, BAT, MHD, MTR, EOB, END
    }

    [Fact]
    public void NoHeaderSegment_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var doc = new EdiDocument { Format = "EDIFACT" };
        doc.Segments.Add(new EdiSegment { Tag = "BGM", Index = 1 });
        var info = InspectEnvelopeNode.InspectEnvelope(ax, new InspectEnvelopeRequest { Document = doc });
        Assert.False(info.Ok);
        Assert.Equal("INVALID_ARGUMENT", info.ErrorCode);
    }
}
