using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class ParseEdifactTest
{
    [Fact]
    public void ParsesKnownDocument_SegmentsAndDelimitersMatchHandComputedValues()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = EdiFixtures.Edifact });

        Assert.True(result.Ok);
        Assert.Equal("", result.ErrorCode);
        Assert.NotNull(result.Document);
        Assert.Equal("EDIFACT", result.Document.Format);
        // UNA declares ':' '+' '.' '?' ' ' '\'' — read from the document itself, not assumed.
        Assert.Equal(":", result.Document.ComponentElementSeparator);
        Assert.Equal("+", result.Document.DataElementSeparator);
        Assert.Equal("'", result.Document.SegmentTerminator);
        Assert.Equal("?", result.Document.ReleaseCharacter);
        // UNA is consumed as advice, not exposed as a segment — 12 real segments follow.
        Assert.Equal(12, result.Document.SegmentCount);
        Assert.Equal(12, result.Document.Segments.Count);

        var bgm = result.Document.Segments[3];
        Assert.Equal("BGM", bgm.Tag);
        Assert.Equal(4, bgm.Index); // 1-based: UNB, UNG, UNH, BGM
        Assert.Equal(3, bgm.Elements.Count);
        Assert.Equal("220", bgm.Elements[0].Components[0]);
        Assert.Equal("ORD1234", bgm.Elements[1].Components[0]);

        var nad1 = result.Document.Segments[5];
        Assert.Equal("NAD", nad1.Tag);
        Assert.Equal("BY", nad1.Elements[0].Components[0]);
        Assert.Equal("BUYER1", nad1.Elements[1].Components[0]);
    }

    [Fact]
    public void EmptyInput_ReturnsStructuredError()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = "" });
        Assert.False(result.Ok);
        Assert.Equal("EMPTY_INPUT", result.ErrorCode);
    }

    [Fact]
    public void MalformedInput_ReturnsStructuredErrorNotCrash()
    {
        IAxiomContext ax = new SharedTestContext();
        // Segment name followed by characters that are not a valid
        // element/segment delimiter — invalid EDIFACT grammar.
        var result = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = "UNB###broken" });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_INPUT", result.ErrorCode);
        Assert.NotEmpty(result.ErrorMessage);
    }

    [Fact]
    public void OversizedInput_ReturnsTooLarge()
    {
        IAxiomContext ax = new SharedTestContext();
        var huge = new string('X', EdiHelper.MaxTextBytes + 1);
        var result = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = huge });
        Assert.False(result.Ok);
        Assert.Equal("TOO_LARGE", result.ErrorCode);
    }
}
