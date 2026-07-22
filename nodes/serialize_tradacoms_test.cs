using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class SerializeTradacomsTest
{
    [Fact]
    public void RoundTrip_ParseThenSerializeThenParse_PreservesStructure()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = EdiFixtures.Tradacoms });
        Assert.True(parsed.Ok);

        var serialized = SerializeTradacomsNode.SerializeTradacoms(ax, new SerializeEdiRequest { Document = parsed.Document });
        Assert.True(serialized.Ok);
        Assert.StartsWith("STX=", serialized.Text);
        Assert.Contains("MHD=1+ORDHDR:9'", serialized.Text);

        var reparsed = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = serialized.Text });
        Assert.True(reparsed.Ok);
        Assert.Equal(parsed.Document.SegmentCount, reparsed.Document.SegmentCount);
        Assert.Equal("SENDER NAME", reparsed.Document.Segments[0].Elements[1].Components[1]);
    }

    [Fact]
    public void EmptyDocument_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = SerializeTradacomsNode.SerializeTradacoms(ax, new SerializeEdiRequest { Document = new EdiDocument { Format = "TRADACOMS" } });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }
}
