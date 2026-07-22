using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class ParseX12Test
{
    [Fact]
    public void ParsesKnownDocument_SegmentsAndDelimitersReadFromIsaHeader()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = EdiFixtures.X12 });

        Assert.True(result.Ok);
        Assert.NotNull(result.Document);
        Assert.Equal("X12", result.Document.Format);
        // Read from the ISA header's own fixed byte positions (3 / 104 / 105), not assumed.
        Assert.Equal("*", result.Document.DataElementSeparator);
        Assert.Equal(":", result.Document.ComponentElementSeparator);
        Assert.Equal("~", result.Document.SegmentTerminator);
        Assert.Equal(10, result.Document.SegmentCount);

        var po1 = result.Document.Segments[6];
        Assert.Equal("PO1", po1.Tag);
        Assert.Equal(7, po1.Index);
        Assert.Equal("10", po1.Elements[1].Components[0]);
        Assert.Equal("EA", po1.Elements[2].Components[0]);
        Assert.Equal("5.99", po1.Elements[3].Components[0]);

        var n1First = result.Document.Segments[4];
        Assert.Equal("N1", n1First.Tag);
        Assert.Equal("BY", n1First.Elements[0].Components[0]);
        Assert.Equal("BUYER NAME", n1First.Elements[1].Components[0]);
    }

    [Fact]
    public void NonIsaStart_ReturnsInvalidInput()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = new string('A', 200) });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_INPUT", result.ErrorCode);
    }

    [Fact]
    public void TooShortForIsaHeader_ReturnsInvalidInput()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = "ISA*00*short" });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_INPUT", result.ErrorCode);
    }

    [Fact]
    public void EmptyInput_ReturnsStructuredError()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = "" });
        Assert.False(result.Ok);
        Assert.Equal("EMPTY_INPUT", result.ErrorCode);
    }
}
