using Musubi.Compiler.AST;
using Musubi.Compiler.Parsing;

namespace Musubi.Compiler.Translating;

public readonly struct TranslatorOut
{
    public readonly Node AST;
    public required CompilationContext Context { get; init; }
}

public static class ParserOutTranslatorExtension
{
    public static TranslatorOut Translate(this ParserOut input)
    {
        Translator t = new(input);
        return t.Translate();
    }
}

public sealed class Translator(ParserOut input)
{
    public TranslatorOut Translate() { throw new NotImplementedException();}
}
