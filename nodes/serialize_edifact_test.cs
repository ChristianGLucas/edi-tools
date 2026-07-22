using Axiom;
using Gen;
using Xunit;

namespace Nodes;

public class SerializeEdifactTest
{
    [Fact]
    public void RoundTrip_ParseThenSerializeThenParse_PreservesStructure()
    {
        IAxiomContext ax = new SharedTestContext();
        var parsed = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = EdiFixtures.Edifact });
        Assert.True(parsed.Ok);

        var serialized = SerializeEdifactNode.SerializeEdifact(ax, new SerializeEdiRequest { Document = parsed.Document });
        Assert.True(serialized.Ok);
        Assert.Contains("UNA", serialized.Text);
        Assert.Contains("BGM+220+ORD1234+9'", serialized.Text);

        // Independent round trip: reparsing the emitted text must reproduce
        // the same structural facts as the original parse.
        var reparsed = ParseEdifactNode.ParseEdifact(ax, new ParseEdiRequest { Text = serialized.Text });
        Assert.True(reparsed.Ok);
        Assert.Equal(parsed.Document.SegmentCount, reparsed.Document.SegmentCount);
        for (int i = 0; i < parsed.Document.Segments.Count; i++)
        {
            Assert.Equal(parsed.Document.Segments[i].Tag, reparsed.Document.Segments[i].Tag);
        }
        var bgm = reparsed.Document.Segments[3];
        Assert.Equal("ORD1234", bgm.Elements[1].Components[0]);
    }

    [Fact]
    public void EmptyDocument_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var result = SerializeEdifactNode.SerializeEdifact(ax, new SerializeEdiRequest { Document = new EdiDocument { Format = "EDIFACT" } });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }

    [Fact]
    public void WrongFormatField_ReturnsInvalidArgument()
    {
        IAxiomContext ax = new SharedTestContext();
        var doc = new EdiDocument { Format = "X12" };
        doc.Segments.Add(new EdiSegment { Tag = "ISA", Index = 1 });
        var result = SerializeEdifactNode.SerializeEdifact(ax, new SerializeEdiRequest { Document = doc });
        Assert.False(result.Ok);
        Assert.Equal("INVALID_ARGUMENT", result.ErrorCode);
    }
}
