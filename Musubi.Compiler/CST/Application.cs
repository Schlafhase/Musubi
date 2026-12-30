namespace Musubi.Compiler.CST
{
    public sealed record Application() : CSTNonLeaf
    {
        public required CSTNode Function { get; set; }
        public required CSTNode Argument { get; set; }
        public override List<CSTNode> Children => [Function, Argument];
    }
}
