namespace Musubi.Compiler.CST
{
    public sealed record Lambda : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string CapturedVariable;
        public string Data => CapturedVariable;

        public required Keyword LambdaToken { get; set; }
        public required Identifier Captured { get; set; }
        public required Keyword DotToken { get; set; }
        public required CSTNode Body { get; set; }

        public override List<CSTNode> Children => [LambdaToken, Captured, DotToken, Body];
    }
}
