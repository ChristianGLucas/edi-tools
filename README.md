# edi-tools

Composable [Axiom](https://axiomide.com) EDI (Electronic Data Interchange) nodes
for UN/EDIFACT, ANSI ASC X12, and TRADACOMS business documents — built for the
Axiom marketplace (`christiangeorgelucas/edi-tools`).

Parse raw interchange text into a structured segment/element/component tree,
serialize that tree back to wire format, inspect interchange/group/message
envelope metadata (sender, receiver, control numbers, date/time, group and
document counts), and query segments by tag — across all three dialects
through one canonical `EdiDocument` envelope.

## Nodes

| Node | Description |
|---|---|
| `ParseEdifact` | Parse UN/EDIFACT interchange text into an `EdiDocument`, reading delimiters from the document's own UNA advice (or EDIFACT defaults). |
| `ParseX12` | Parse ANSI ASC X12 interchange text, reading delimiters from the fixed byte positions of the document's own ISA header. |
| `ParseTradacoms` | Parse TRADACOMS interchange text (dialect-default delimiters — TRADACOMS has no per-document delimiter advice). |
| `SerializeEdifact` | Build UN/EDIFACT wire text from an `EdiDocument`, emitting a matching UNA advice segment. |
| `SerializeX12` | Build ANSI ASC X12 wire text from an `EdiDocument`. |
| `SerializeTradacoms` | Build TRADACOMS wire text from an `EdiDocument`. |
| `InspectEnvelope` | Extract interchange/group/message envelope metadata from a parsed `EdiDocument` (works across all three dialects). |
| `GetSegments` | Filter a parsed `EdiDocument`'s segments down to those matching a tag. |

## Implementation

Wraps [indice.Edi / EDI.Net](https://github.com/indice-co/EDI.Net) (MIT), a
ground-up, dependency-free grammar-level EDI reader/writer supporting EDIFACT,
X12, and TRADACOMS. Stateless, offline, deterministic; every node returns a
structured error rather than crashing on malformed input, and input is capped
at 5 MiB / 50,000 segments.

## License

MIT — see [LICENSE](./LICENSE).
