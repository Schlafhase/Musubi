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

string FacSourceNoIncludes = File.ReadAllText("./factorial.mbi");
ParserOut result = getResult(FacSourceNoIncludes, "factorial.mbi");
Console.WriteLine(result.CST.GetStringRepresentation(true));

Console.WriteLine(result.CST.ToJson());
File.WriteAllText("json.json", result.CST.ToJson());
