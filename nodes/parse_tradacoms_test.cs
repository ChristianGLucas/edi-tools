using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class ParseTradacomsTest
{
    [Fact]
    public void ParsesKnownDocument_SegmentsAndDefaultDelimitersMatchHandComputedValues()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = EdiFixtures.Tradacoms });

        Assert.True(result.Ok);
        Assert.NotNull(result.Document);
        Assert.Equal("TRADACOMS", result.Document.Format);
        // TRADACOMS has no per-document delimiter advice — always the dialect defaults.
        Assert.Equal(":", result.Document.ComponentElementSeparator);
        Assert.Equal("+", result.Document.DataElementSeparator);
        Assert.Equal("'", result.Document.SegmentTerminator);
        Assert.Equal(8, result.Document.SegmentCount);

        var stx = result.Document.Segments[0];
        Assert.Equal("STX", stx.Tag);
        Assert.Equal("SENDERID", stx.Elements[1].Components[0]);
        Assert.Equal("SENDER NAME", stx.Elements[1].Components[1]);

        var mhd = result.Document.Segments[2];
        Assert.Equal("MHD", mhd.Tag);
        Assert.Equal("1", mhd.Elements[0].Components[0]);
        Assert.Equal("ORDHDR", mhd.Elements[1].Components[0]);
    }

    [Fact]
    public void EmptyInput_ReturnsStructuredError()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = "" });
        Assert.False(result.Ok);
        Assert.Equal("EMPTY_INPUT", result.ErrorCode);
    }

    [Fact]
    public void MalformedInput_ReturnsStructuredErrorNotCrash()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseTradacomsNode.ParseTradacoms(ax, new ParseEdiRequest { Text = "STX###broken" });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_INPUT", result.ErrorCode);
    }
}
