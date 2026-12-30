namespace Musubi.Compiler.CST
{
    public sealed record LetIn : CSTNonLeaf
    {
        public required Keyword LetToken { get; set; }
        public required Definitions Definitions { get; set; }
        public required Keyword InToken { get; set; }
        public required CSTNode Body { get; set; }
        public override List<CSTNode> Children => [LetToken, Definitions, InToken, Body];
    }
}
