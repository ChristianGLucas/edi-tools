using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class GetSegmentsTest
{
    [Fact]
    public void FiltersMatchingTagsInWireOrder()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = EdiFixtures.X12 });
        var result = GetSegmentsNode.GetSegments(ax, new GetSegmentsRequest { Document = parsed.Document, Tag = "N1" });

        Assert.True(result.Ok);
        Assert.Equal(2, result.Count);
        Assert.Equal(2, result.Segments.Count);
        Assert.Equal(5, result.Segments[0].Index);
        Assert.Equal("BUYER NAME", result.Segments[0].Elements[1].Components[0]);
        Assert.Equal(6, result.Segments[1].Index);
        Assert.Equal("SUPPLIER NAME", result.Segments[1].Elements[1].Components[0]);
    }

    [Fact]
    public void NoMatch_ReturnsEmptyListNotError()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = EdiFixtures.X12 });
        var result = GetSegmentsNode.GetSegments(ax, new GetSegmentsRequest { Document = parsed.Document, Tag = "ZZZ" });

        Assert.True(result.Ok);
        Assert.Equal(0, result.Count);
        Assert.Empty(result.Segments);
    }

    [Fact]
    public void EmptyDocument_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = GetSegmentsNode.GetSegments(ax, new GetSegmentsRequest { Document = new EdiDocument(), Tag = "N1" });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }
}
