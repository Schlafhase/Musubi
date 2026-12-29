namespace Musubi.Compiler.CST
{
    public record class Fixity
    {
        public required Associativity Associativity;
        public required int BindingPrecedence;
    }

    public sealed record Definition() : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string Name;
        public Fixity? InfixOptions;

        public string Data => Name;
    }
}