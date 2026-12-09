namespace Musubi.Compiler.CST
{
    public struct InfixOptions
    {
        public required Associativity Associativity;
        public required int BindingPrecedence;
    }

    public sealed record Definition() : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string Name;
        public InfixOptions? InfixOptions;

        public string Data => Name;
    }
}