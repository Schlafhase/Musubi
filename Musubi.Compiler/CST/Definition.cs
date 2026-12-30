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

        public Keyword? InfixKeyword { get; set; }
        public NumberLiteral? BindingPrecedence { get; set; }
        public required Identifier Identifier { get; set; }
        public required Keyword DefinitionToken { get; set; }
        public required CSTNode Body { get; set; }

#pragma warning disable CS8604 // Possible null reference argument.
        public override List<CSTNode> Children =>
            [
                .. new List<CSTNode?>
                {
                    InfixKeyword,
                    BindingPrecedence,
                    Identifier,
                    DefinitionToken,
                    Body,
                }.Where(n => n is not null),
            ];
#pragma warning restore CS8604 // Possible null reference argument.
    }
}
