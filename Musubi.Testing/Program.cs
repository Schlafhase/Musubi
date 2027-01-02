using Musubi.Compiler;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Parsing;
using Musubi.Compiler.Scanning;

string FacSourceNoIncludes = File.ReadAllText("./factorial.mbi");

MusubiSource s = new(FacSourceNoIncludes, new FileInfo("./factorial.mbi"));
CompilationContext c = new(s);
ExpanderOut expanded = c.ScanTokens().Expand();
ParserOut result = expanded.Parse();

Console.WriteLine(result.CST.ReconstructSource());

c.ErrorLogger.ReportAll();

File.WriteAllText("json.json", result.CST.ToJson());
