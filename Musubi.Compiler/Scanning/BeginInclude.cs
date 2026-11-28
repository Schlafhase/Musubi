namespace Musubi.Compiler.Scanning
{
    public sealed record BeginInclude(string IncludedFile, string Lexeme) : Trivia
    {
        public override string ToString()
        {
            return Lexeme;
        }
    }
}
