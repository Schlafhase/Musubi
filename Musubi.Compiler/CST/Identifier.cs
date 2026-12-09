namespace Musubi.Compiler.CST
{
    public sealed record Identifier : CSTNode, ICSTDataNode<string>
    {
        public required string Name;
        public string Data => Name;
    }
}