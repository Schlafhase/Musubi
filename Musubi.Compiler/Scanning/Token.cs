namespace Musubi.Compiler.Scanning
{
    public record Token(TokenType Type, string Lexeme, int Line, int Column, string Filename)
    {
        public object? Literal { get; init; }
        public List<Trivia> LeadingTrivia {get;set;} = [];
        public List<Trivia> TrailingTrivia {get;set;} = [];
        public string? DocString { get; init; }
        public CodeRange Range =>
            new(new(Filename, Line, Column), new(Filename, Line, Column + Lexeme.Length));
        public CodeRange? IncludedAt {get;set;}

        public required int Index {get; set;}

        public bool LastOnLine => (TrailingTrivia.Count > 0 && TrailingTrivia[^1] is Newline) || Type == TokenType.EOF;

        public override string ToString()
        {
            return Type + " " + Lexeme + " at line " + Line + " column " + Column;
        }

        // public Token(Token t)
        // {
        //     Type = t.Type;
        //     Lexeme = t.Lexeme;
        //     Line = t.Line;
        //     Column = t.Column;
        //     Filename = t.Filename;
        // }
    }
}