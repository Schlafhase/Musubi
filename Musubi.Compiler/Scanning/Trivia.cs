namespace Musubi.Compiler.Scanning
{
    public abstract record Trivia
    {
        public override string ToString() => "";
        public string Type => GetType().Name;
    }
}