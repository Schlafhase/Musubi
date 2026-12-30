namespace Musubi.Compiler.CST
{
    public record class Fixity
    {
        public required Associativity Associativity { get; set; }
        public required int BindingPrecedence { get; set; }
    }

    public sealed record Definition() : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string Name;
        public Fixity? Fixity { get; set; }

        public string Data => Name;
    }
}
