namespace Musubi.Compiler.CST
{
    public abstract record CSTNonLeaf : CSTNode
    {
        public List<CSTNode> Children { get; set; } = [];
    }
}
