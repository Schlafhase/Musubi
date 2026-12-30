namespace Musubi.Compiler.CST
{
    public sealed record Document() : CSTNonLeaf
    {
        public required CSTNode Root { get; set; }
        public override List<CSTNode> Children => [Root];
    }
}
