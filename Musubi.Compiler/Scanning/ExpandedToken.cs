namespace Musubi.Compiler.Scanning
{
    public sealed record ExpandedToken(Token Token) : Trivia
    {
        public override string ToString()
        {
            return Token.Lexeme;
        }
    }
}