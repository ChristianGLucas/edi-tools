using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class SerializeX12Test
{
    [Fact]
    public void RoundTrip_ParseThenSerializeThenParse_PreservesStructureAndDelimiters()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = EdiFixtures.X12 });
        Assert.True(parsed.Ok);

        var serialized = SerializeX12Node.SerializeX12(ax, new SerializeEdiRequest { Document = parsed.Document });
        Assert.True(serialized.Ok);
        Assert.StartsWith("ISA*", serialized.Text);
        Assert.Contains("PO1*1*10*EA*5.99**VP*ITEM001~", serialized.Text);

        var reparsed = ParseX12Node.ParseX12(ax, new ParseEdiRequest { Text = serialized.Text });
        Assert.True(reparsed.Ok);
        Assert.Equal(parsed.Document.SegmentCount, reparsed.Document.SegmentCount);
        Assert.Equal("*", reparsed.Document.DataElementSeparator);
        Assert.Equal(":", reparsed.Document.ComponentElementSeparator);
        Assert.Equal("~", reparsed.Document.SegmentTerminator);
        var po1 = reparsed.Document.Segments[6];
        Assert.Equal("ITEM001", po1.Elements[6].Components[0]);
    }

    [Fact]
    public void EmptyDocument_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = SerializeX12Node.SerializeX12(ax, new SerializeEdiRequest { Document = new EdiDocument { Format = "X12" } });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }

    [Fact]
    public void WrongFormatField_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var doc = new EdiDocument { Format = "EDIFACT" };
        doc.Segments.Add(new EdiSegment { Tag = "UNB", Index = 1 });
        var result = SerializeX12Node.SerializeX12(ax, new SerializeEdiRequest { Document = doc });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }
}
