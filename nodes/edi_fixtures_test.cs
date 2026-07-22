// Shared realistic sample documents and AxiomContext test double for node
// tests. Not a node — filename ends in _test.cs so the deploy build's
// `<Compile Remove="**/*_test.cs" />` excludes it (it is test-only,
// referenced only from other *_test.cs files in this directory).
using System.Collections.Generic;
using Axiom;

namespace Nodes;

// A no-op AxiomContext shared by every node test in this package.
// Reflection exposes an empty graph, mutation is a sink.
internal sealed class SharedTestContext : IAxiomContext
{
    public IAxiomContext.ILogger Log() => new NoopLog();
    public IAxiomContext.ISecrets Secrets() => new NoopSecrets();
    public string ExecutionId() => "test-execution-id";
    public string FlowId() => "test-flow-id";
    public string TenantId() => "test-tenant-id";
    public IAxiomContext.IReflection Reflection() => new NoopReflection();
    public IAxiomContext.IMutation Mutation() => new NoopMutation();

    private sealed class NoopLog : IAxiomContext.ILogger
    {
        public void Debug(string m, IDictionary<string, string>? a = null) {}
        public void Info(string m, IDictionary<string, string>? a = null) {}
        public void Warn(string m, IDictionary<string, string>? a = null) {}
        public void Error(string m, IDictionary<string, string>? a = null) {}
    }
    private sealed class NoopSecrets : IAxiomContext.ISecrets
    {
        public (string Value, bool Found) Get(string name) => ("", false);
        public IAxiomContext.SecretStatus Status(string name) => IAxiomContext.SecretStatus.Unset;
    }
    private sealed class NoopReflection : IAxiomContext.IReflection
    {
        public IAxiomContext.IFlowReflection Flow() => new NoopFlow();
        private sealed class NoopFlow : IAxiomContext.IFlowReflection
        {
            public IReadOnlyList<IAxiomContext.ReflectionNode> Nodes() => new List<IAxiomContext.ReflectionNode>();
            public IReadOnlyList<IAxiomContext.ReflectionEdge> Edges() => new List<IAxiomContext.ReflectionEdge>();
            public IReadOnlyList<IAxiomContext.ReflectionEdge> LoopEdges() => new List<IAxiomContext.ReflectionEdge>();
            public IAxiomContext.FlowPosition Position() => new IAxiomContext.FlowPosition(0, 0, new Dictionary<int, int>(), new List<string>());
            public string GraphId() => "";
        }
    }
    private sealed class NoopMutation : IAxiomContext.IMutation
    {
        public IAxiomContext.IFlowMutation Flow() => new FlowMut();
        private sealed class FlowMut : IAxiomContext.IFlowMutation
        {
            public int AddNode(string pkg, string ver, IAxiomContext.CanvasPosition? pos) => 0;
            public void AddEdge(int src, int dst, IAxiomContext.EdgeCondition? cond) {}
        }
    }
}

internal static class EdiFixtures
{
    // A minimal but structurally realistic UN/EDIFACT ORDERS interchange:
    // one interchange (UNB/UNZ), one functional group (UNG/UNE), one
    // ORDERS message (UNH/UNT) with a header, a date, two trading
    // partners, and one line item. 12 segments after the UNA advice.
    public const string Edifact =
        "UNA:+.? '\n" +
        "UNB+UNOC:3+SENDERID:14+RECEIVERID:14+201005:1000+REF0001'\n" +
        "UNG+ORDERS+SENDERID+RECEIVERID+201005:1000+1+UN+D:96A'\n" +
        "UNH+1+ORDERS:D:96A:UN'\n" +
        "BGM+220+ORD1234+9'\n" +
        "DTM+137:20201005:102'\n" +
        "NAD+BY+BUYER1::92'\n" +
        "NAD+SU+SUPPLIER1::92'\n" +
        "LIN+1++ITEM001:BP'\n" +
        "QTY+21:100'\n" +
        "UNT+8+1'\n" +
        "UNE+1+1'\n" +
        "UNZ+1+REF0001'\n";

    // A minimal but structurally realistic ANSI ASC X12 850 (purchase
    // order) interchange. The ISA segment is exactly 106 characters
    // (105 + segment terminator) per the X12 fixed-width convention, with
    // element separator '*' at byte 3, component separator ':' at byte
    // 104, and segment terminator '~' at byte 105. 10 segments total.
    public const string X12 =
        "ISA*00*          *00*          *ZZ*SENDERID       *ZZ*RECEIVERID     *201005*1000*U*00401*000000001*0*T*:~\n" +
        "GS*PO*SENDERID*RECEIVERID*20201005*1000*1*X*004010~\n" +
        "ST*850*0001~\n" +
        "BEG*00*SA*PO12345**20201005~\n" +
        "N1*BY*BUYER NAME~\n" +
        "N1*SU*SUPPLIER NAME~\n" +
        "PO1*1*10*EA*5.99**VP*ITEM001~\n" +
        "SE*6*0001~\n" +
        "GE*1*1~\n" +
        "IEA*1*000000001~\n";

    // A minimal but structurally realistic TRADACOMS interchange: STX
    // header, one batch (BAT/EOB), one ORDHDR message (MHD/MTR), and a
    // couple of body segments. 8 segments total. TRADACOMS has no
    // per-document delimiter advice, so this uses the dialect defaults
    // ('=' segment-name delimiter, ':' component separator, '+' data
    // separator, '\'' segment terminator).
    public const string Tradacoms =
        "STX=ANA:1+SENDERID:SENDER NAME+RECEIVERID:RECEIVER NAME+201005:1000+REF0001++TRADACOMS'\n" +
        "BAT=1+ORDHDR'\n" +
        "MHD=1+ORDHDR:9'\n" +
        "CLD=201005:BUYERCODE'\n" +
        "FIL=INV0001:1:201005'\n" +
        "MTR=5'\n" +
        "EOB=1'\n" +
        "END=1+REF0001'\n";
}
