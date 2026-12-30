namespace Musubi.Compiler.CST
{
    public sealed record NumberLiteral : Literal<int>
    {
        public required NumeralEncoding Encoding {get; set;}
    }
}