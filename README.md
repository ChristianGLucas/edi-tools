# edi-tools

Composable [Axiom](https://axiomide.com) EDI (Electronic Data Interchange) nodes
for UN/EDIFACT, ANSI ASC X12, and TRADACOMS business documents — built for the
Axiom marketplace (`christiangeorgelucas/edi-tools`).

Parse raw interchange text into a structured segment/element/component tree,
serialize that tree back to wire format, inspect interchange/group/message
envelope metadata (sender, receiver, control numbers, date/time, group and
document counts), and query segments by tag — across all three dialects
through one canonical `EdiDocument` envelope.

## Use it from your agent or app

Every node in this package is a **live, auto-scaling API endpoint** on the
[Axiom](https://axiomide.com) marketplace — call it from an AI agent or your own
code, with nothing to self-host.

**📦 See it on the marketplace:**
https://dev.axiomide.com/marketplace/christiangeorgelucas/edi-tools@0.1.0

**Hook it up to an AI agent (MCP).** Add Axiom's hosted MCP server to any MCP
client and every node becomes a typed tool your agent can call — search the
catalog, inspect a schema, and invoke it directly.

```bash
# Claude Code
claude mcp add --transport http axiom https://api.axiomide.com/mcp \
  --header "Authorization: Bearer $AXIOM_API_KEY"
```

Claude Desktop, Cursor, or any config-based client:

```json
{
  "mcpServers": {
    "axiom": {
      "type": "http",
      "url": "https://api.axiomide.com/mcp",
      "headers": { "Authorization": "Bearer YOUR_AXIOM_API_KEY" }
    }
  }
}
```

**Call it from the CLI.**

```bash
axiom invoke christiangeorgelucas/edi-tools/ParseEdifact --input '{ ... }'
```

**Call it over HTTP.**

```bash
curl -X POST https://api.axiomide.com/invocations/v1/nodes/christiangeorgelucas/edi-tools/0.1.0/ParseEdifact \
  -H "Authorization: Bearer $AXIOM_API_KEY" \
  -H 'Content-Type: application/json' \
  -d '{ ... }'
```

> Input/output schema for each node is on the marketplace page above, or via
> `axiom inspect node christiangeorgelucas/edi-tools/ParseEdifact`.

### Get started free

Install the CLI:

```bash
# macOS / Linux — Homebrew
brew install axiomide/tap/axiom

# macOS / Linux — install script
curl -fsSL https://raw.githubusercontent.com/AxiomIDE/axiom-releases/main/install.sh | sh
```

**Windows:** download the `windows/amd64` `.zip` from the
[releases page](https://github.com/AxiomIDE/axiom-releases/releases), unzip it,
and put `axiom.exe` on your `PATH`.

Then `axiom version` to verify, `axiom login` (GitHub or Google) to authenticate,
and create an API key under **Console → API Keys**. Docs and sign-up at
**[axiomide.com](https://axiomide.com)**.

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
