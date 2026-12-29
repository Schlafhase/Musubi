namespace Musubi.Compiler.CST
{
    public sealed record Lambda : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string CapturedVariable;
        public string Data => CapturedVariable;
    }
}