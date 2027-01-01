namespace Musubi.Compiler.Scanning
{
    public record Token(TokenType Type, string Lexeme)
    {
        public object? Literal { get; init; }
        public List<Trivia> LeadingTrivia { get; set; } = [];
        public List<Trivia> TrailingTrivia { get; set; } = [];
        public string? DocString { get; init; }

        public required CodeRange Range { get; set; }

        public CodeRange? IncludedAt { get; set; }

        public required int Index { get; set; }

        public bool LastOnLine =>
            (TrailingTrivia.Count > 0 && TrailingTrivia[^1] is Newline) || Type == TokenType.EOF;

        public override string ToString()
        {
            return Type
                + " "
                + Lexeme
                + " at line "
                + Range.Start.Line
                + " column "
                + Range.Start.Column;
        }
    }
}
