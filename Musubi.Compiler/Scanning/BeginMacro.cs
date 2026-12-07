namespace Musubi.Compiler.Scanning
{
    public sealed record BeginMacro(string MacroName) : Trivia
    {
        public override string ToString()
        {
            return MacroName;
        }
    }
}
