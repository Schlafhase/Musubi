namespace Musubi.Compiler.CST
{
    public abstract record CSTNonLeaf : CSTNode
    {
        public abstract IEnumerable<CSTNode> Children { get; }
    }
}
