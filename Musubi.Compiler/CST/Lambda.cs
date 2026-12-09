namespace Musubi.Compiler.CST
{
    public sealed record Lambda : CSTNode, ICSTDataNode<string>
    {
        public required string CapturedVariable;
        public string Data => CapturedVariable;
    }
}