// Shared helper logic for the edi-tools node handlers.
//
// This is NOT a node — it is plain shared source under nodes/ that every node
// handler calls into: converting between the package's proto EdiDocument and
// indice.Edi's grammar-level EdiReader/EdiWriter token stream, per-dialect
// delimiter detection, a uniform structured-error convention, and the size
// guards that bound cost on caller-controlled input.
using System;
using System.Globalization;
using System.IO;
using System.Text;
using Gen;
using indice.Edi;

namespace Nodes;

internal static class EdiHelper
{
    // Stable structured-error tokens returned in every message's error_code field.
    public const string ErrEmptyInput = "EMPTY_INPUT";
    public const string ErrInvalidArgument = "INVALID_ARGUMENT";
    public const string ErrInvalidInput = "INVALID_INPUT";
    public const string ErrTooLarge = "TOO_LARGE";

    // Caller-controlled input is bounded before any allocation/parse work
    // begins — a document can legitimately be large, but never unbounded.
    public const int MaxTextBytes = 5 * 1024 * 1024; // 5 MiB
    public const int MaxSegments = 50_000;

    public static readonly string[] KnownFormats = { "EDIFACT", "X12", "TRADACOMS" };

    // ---- Grammar -----------------------------------------------------

    public static EdiGrammar? NewGrammar(string format) => format switch
    {
        "EDIFACT" => (EdiGrammar)EdiGrammar.NewEdiFact(),
        "X12" => (EdiGrammar)EdiGrammar.NewX12(),
        "TRADACOMS" => (EdiGrammar)EdiGrammar.NewTradacoms(),
        _ => null,
    };

    // X12 has no UNA-equivalent auto-detected by indice.Edi, but the ISA
    // header's own fixed byte positions declare the real delimiters in
    // use (byte 3 = data-element separator, byte 104 = component-element
    // separator, byte 105 = segment terminator — the standard X12
    // convention). Reading them here means files using non-default
    // delimiters still parse correctly instead of silently misparsing
    // against the library's "*"/">"/"~" defaults.
    public static bool TryReadX12IsaDelimiters(string text, out char elementSep, out char componentSep, out char segmentTerm, out string error)
    {
        elementSep = componentSep = segmentTerm = '\0';
        error = "";
        if (text.Length < 106)
        {
            error = "text is too short to contain a complete ISA segment (need at least 106 characters)";
            return false;
        }
        if (text[0] != 'I' || text[1] != 'S' || text[2] != 'A')
        {
            error = "X12 interchange text must start with an ISA segment";
            return false;
        }
        elementSep = text[3];
        componentSep = text[104];
        segmentTerm = text[105];
        return true;
    }

    private static char? SingleCharOrNull(string field, char fallback)
    {
        if (string.IsNullOrEmpty(field)) return fallback;
        return field[0];
    }

    private static bool TryApplyDocumentDelimiters(EdiGrammar grammar, EdiDocument doc, out string error)
    {
        error = "";
        bool anySet = !string.IsNullOrEmpty(doc.SegmentTerminator) ||
                      !string.IsNullOrEmpty(doc.DataElementSeparator) ||
                      !string.IsNullOrEmpty(doc.ComponentElementSeparator) ||
                      !string.IsNullOrEmpty(doc.SegmentNameDelimiter) ||
                      !string.IsNullOrEmpty(doc.ReleaseCharacter);
        if (!anySet) return true; // keep dialect defaults

        foreach (var (name, val) in new[] {
            ("segment_terminator", doc.SegmentTerminator),
            ("data_element_separator", doc.DataElementSeparator),
            ("component_element_separator", doc.ComponentElementSeparator),
            ("segment_name_delimiter", doc.SegmentNameDelimiter),
        })
        {
            if (!string.IsNullOrEmpty(val) && val.Length != 1)
            {
                error = $"{name} must be exactly one character, got \"{val}\"";
                return false;
            }
        }
        if (!string.IsNullOrEmpty(doc.ReleaseCharacter) && doc.ReleaseCharacter.Length != 1)
        {
            error = "release_character must be exactly one character or empty";
            return false;
        }

        char dataSep = SingleCharOrNull(doc.DataElementSeparator, grammar.DataElementSeparator)!.Value;
        char compSep = SingleCharOrNull(doc.ComponentElementSeparator, grammar.ComponentDataElementSeparator)!.Value;
        char segTerm = SingleCharOrNull(doc.SegmentTerminator, grammar.SegmentTerminator)!.Value;
        // segment_name_delimiter is NOT the same as data_element_separator for
        // every dialect (TRADACOMS uses "=" vs "+") — fall back to the
        // dialect's own default, never to dataSep.
        char segNameDelim = SingleCharOrNull(doc.SegmentNameDelimiter, grammar.SegmentNameDelimiter)!.Value;
        char? release = string.IsNullOrEmpty(doc.ReleaseCharacter) ? grammar.ReleaseCharacter : doc.ReleaseCharacter[0];

        grammar.SetAdvice(
            segmentNameDelimiter: segNameDelim,
            dataElementSeparator: dataSep,
            componentDataElementSeparator: compSep,
            segmentTerminator: segTerm,
            releaseCharacter: release,
            reserved: grammar.Reserved.Length > 0 ? grammar.Reserved[0] : null,
            decimalMark: grammar.DecimalMark);
        return true;
    }

    // ---- Parse ---------------------------------------------------------

    public static ParseEdiResult Parse(string text, string format)
    {
        if (string.IsNullOrEmpty(text))
            return Fail(ErrEmptyInput, "text is empty");

        if (Encoding.UTF8.GetByteCount(text) > MaxTextBytes)
            return Fail(ErrTooLarge, $"text exceeds the {MaxTextBytes}-byte limit");

        var grammar = NewGrammar(format);
        if (grammar is null)
            return Fail(ErrInvalidArgument, $"unknown format \"{format}\" — expected one of EDIFACT, X12, TRADACOMS");

        if (format == "X12")
        {
            if (!TryReadX12IsaDelimiters(text, out var elementSep, out var componentSep, out var segTerm, out var err))
                return Fail(ErrInvalidInput, err);
            grammar.SetAdvice(
                segmentNameDelimiter: elementSep,
                dataElementSeparator: elementSep,
                componentDataElementSeparator: componentSep,
                segmentTerminator: segTerm,
                releaseCharacter: null,
                reserved: null,
                decimalMark: '.');
        }

        var doc = new EdiDocument { Format = format };
        EdiSegment? currentSeg = null;
        EdiElement? currentEl = null;
        int segIndex = 0;

        try
        {
            using var reader = new EdiTextReader(new StringReader(text), grammar);
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case EdiToken.SegmentName:
                        segIndex++;
                        if (segIndex > MaxSegments)
                            return Fail(ErrTooLarge, $"document exceeds the {MaxSegments}-segment limit");
                        currentSeg = new EdiSegment { Tag = (string)reader.Value!, Index = segIndex };
                        doc.Segments.Add(currentSeg);
                        currentEl = null;
                        break;
                    case EdiToken.ElementStart:
                        currentEl = new EdiElement();
                        currentSeg!.Elements.Add(currentEl);
                        break;
                    case EdiToken.ComponentStart:
                        // Same element continues; the next value token appends to it.
                        break;
                    case EdiToken.String:
                    case EdiToken.Null:
                        if (currentSeg is null)
                            return Fail(ErrInvalidInput, "value encountered before any segment name");
                        if (currentEl is null)
                        {
                            currentEl = new EdiElement();
                            currentSeg.Elements.Add(currentEl);
                        }
                        currentEl.Components.Add(reader.TokenType == EdiToken.Null ? "" : (string)reader.Value!);
                        break;
                }
            }
        }
        catch (EdiReaderException ex)
        {
            return Fail(ErrInvalidInput, ex.Message);
        }
        catch (EdiException ex)
        {
            return Fail(ErrInvalidInput, ex.Message);
        }

        doc.SegmentTerminator = grammar.SegmentTerminator.ToString();
        doc.DataElementSeparator = grammar.DataElementSeparator.ToString();
        doc.ComponentElementSeparator = grammar.ComponentDataElementSeparator.ToString();
        doc.ReleaseCharacter = grammar.ReleaseCharacter?.ToString() ?? "";
        doc.SegmentNameDelimiter = grammar.SegmentNameDelimiter.ToString();
        doc.SegmentCount = doc.Segments.Count;

        return new ParseEdiResult { Ok = true, Document = doc };
    }

    private static ParseEdiResult Fail(string code, string message) =>
        new() { Ok = false, ErrorCode = code, ErrorMessage = message };

    // ---- Serialize -------------------------------------------------------

    public static SerializeEdiResult Serialize(EdiDocument? doc, string expectedFormat)
    {
        if (doc is null || doc.Segments.Count == 0)
            return FailSerialize(ErrInvalidArgument, "document has no segments");
        if (doc.Format != expectedFormat)
            return FailSerialize(ErrInvalidArgument, $"document.format is \"{doc.Format}\", expected \"{expectedFormat}\"");

        var grammar = NewGrammar(expectedFormat);
        if (grammar is null)
            return FailSerialize(ErrInvalidArgument, $"unknown format \"{expectedFormat}\"");

        if (!TryApplyDocumentDelimiters(grammar, doc, out var err))
            return FailSerialize(ErrInvalidArgument, err);

        var output = new StringBuilder();
        try
        {
            using (var writer = new EdiTextWriter(new StringWriter(output), grammar))
            {
                writer.WriteServiceStringAdvice(); // no-op for dialects without a UNA-equivalent
                foreach (var seg in doc.Segments)
                {
                    if (string.IsNullOrEmpty(seg.Tag))
                        return FailSerialize(ErrInvalidArgument, "a segment has an empty tag");
                    writer.WriteToken(EdiToken.SegmentName, seg.Tag);
                    for (int i = 0; i < seg.Elements.Count; i++)
                    {
                        if (i > 0) writer.WriteToken(EdiToken.ElementStart);
                        var el = seg.Elements[i];
                        if (el.Components.Count == 0)
                        {
                            writer.WriteToken(EdiToken.Null);
                            continue;
                        }
                        for (int j = 0; j < el.Components.Count; j++)
                        {
                            if (j > 0) writer.WriteToken(EdiToken.ComponentStart);
                            var comp = el.Components[j];
                            if (string.IsNullOrEmpty(comp))
                                writer.WriteToken(EdiToken.Null);
                            else
                                writer.WriteValue(comp, null);
                        }
                    }
                }
            }
        }
        catch (EdiWriterException ex)
        {
            return FailSerialize(ErrInvalidArgument, ex.Message);
        }
        catch (EdiException ex)
        {
            return FailSerialize(ErrInvalidArgument, ex.Message);
        }

        return new SerializeEdiResult { Ok = true, Text = output.ToString() };
    }

    private static SerializeEdiResult FailSerialize(string code, string message) =>
        new() { Ok = false, ErrorCode = code, ErrorMessage = message };

    // ---- Envelope --------------------------------------------------------

    private static readonly (string format, string ihdr, string itrl, string ghdr, string gtrl, string mhdr, string mtrl)[] EnvelopeTags =
    {
        ("EDIFACT", "UNB", "UNZ", "UNG", "UNE", "UNH", "UNT"),
        ("X12", "ISA", "IEA", "GS", "GE", "ST", "SE"),
        ("TRADACOMS", "STX", "END", "BAT", "EOB", "MHD", "MTR"),
    };

    public static EnvelopeInfo InspectEnvelope(EdiDocument? doc)
    {
        if (doc is null || doc.Segments.Count == 0)
            return FailEnvelope(ErrInvalidArgument, "document has no segments");

        var tags = Array.Find(EnvelopeTags, t => t.format == doc.Format);
        if (tags.format is null)
            return FailEnvelope(ErrInvalidArgument, $"unknown format \"{doc.Format}\" — expected one of EDIFACT, X12, TRADACOMS");

        EdiSegment? header = null;
        var envelopeSegments = new System.Collections.Generic.List<EdiSegment>();
        int groupCount = 0, docCount = 0;
        foreach (var seg in doc.Segments)
        {
            if (seg.Tag == tags.ihdr) { header = seg; envelopeSegments.Add(seg); }
            else if (seg.Tag == tags.itrl) envelopeSegments.Add(seg);
            else if (seg.Tag == tags.ghdr) { groupCount++; envelopeSegments.Add(seg); }
            else if (seg.Tag == tags.gtrl) envelopeSegments.Add(seg);
            else if (seg.Tag == tags.mhdr) { docCount++; envelopeSegments.Add(seg); }
            else if (seg.Tag == tags.mtrl) envelopeSegments.Add(seg);
        }

        if (header is null)
            return FailEnvelope(ErrInvalidArgument, $"no {tags.ihdr} interchange header segment found");

        var info = new EnvelopeInfo
        {
            Ok = true,
            Format = doc.Format,
            GroupCount = groupCount,
            DocumentCount = docCount,
        };
        info.EnvelopeSegments.AddRange(envelopeSegments);

        string Comp(EdiSegment seg, int elIdx, int compIdx = 0)
        {
            if (elIdx >= seg.Elements.Count) return "";
            var comps = seg.Elements[elIdx].Components;
            return compIdx < comps.Count ? comps[compIdx] : "";
        }

        switch (doc.Format)
        {
            case "EDIFACT":
                // UNB+SYNTAX:VER+SENDER:QUAL+RECEIVER:QUAL+DATE:TIME+CONTROLREF...
                info.SenderId = Comp(header, 1, 0);
                info.ReceiverId = Comp(header, 2, 0);
                info.Date = Comp(header, 3, 0);
                info.Time = Comp(header, 3, 1);
                info.ControlReference = Comp(header, 4, 0);
                break;
            case "X12":
                // ISA06=SenderID (element idx5), ISA08=ReceiverID (idx7), ISA09=Date(idx8), ISA10=Time(idx9), ISA13=ControlNumber(idx12)
                info.SenderId = Comp(header, 5).Trim();
                info.ReceiverId = Comp(header, 7).Trim();
                info.Date = Comp(header, 8);
                info.Time = Comp(header, 9);
                info.ControlReference = Comp(header, 12);
                break;
            case "TRADACOMS":
                // STX+ANA:1+SENDER:name+RECEIVER:name+DATE:TIME+REF...
                info.SenderId = Comp(header, 1, 0);
                info.ReceiverId = Comp(header, 2, 0);
                info.Date = Comp(header, 3, 0);
                info.Time = Comp(header, 3, 1);
                info.ControlReference = Comp(header, 4, 0);
                break;
        }

        return info;
    }

    private static EnvelopeInfo FailEnvelope(string code, string message) =>
        new() { Ok = false, ErrorCode = code, ErrorMessage = message };
}
