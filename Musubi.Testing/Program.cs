using Musubi.Compiler;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Parsing;
using Musubi.Compiler.Scanning;

static ParserOut getResult(string source, string filename)
{
    MusubiSource s = new(source, new FileInfo(filename));
    CompilationContext c = new(s, new ErrorLogger());
    return c.ScanTokens().Expand().Parse();
}

const string FacSourceNoIncludes = """
let
  infixl 10 * := 0,
  fac :=
    rec (\fac.\n. ; rec is the Z fix-point combinator
      n 1s (\p.n * (fac p))
    )
in
  (fac 5s) | toString<ints>
""";

ParserOut result = getResult(FacSourceNoIncludes, "factorial.mbi");
Console.WriteLine(result.CST.GetStringRepresentation(true));

Console.WriteLine(result.CST.ToJson());
