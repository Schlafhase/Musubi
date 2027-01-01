using System.Text.Json;
using Musubi.Compiler;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Parsing;
using Musubi.Compiler.Scanning;

ErrorLogger e = new();
e.FilenameToSource.Add(Path.GetFullPath("./factorial.mbi"), File.ReadAllText("./factorial.mbi"));

string FacSourceNoIncludes = File.ReadAllText("./factorial.mbi");

MusubiSource s = new(FacSourceNoIncludes, new FileInfo("./factorial.mbi"));
CompilationContext c = new(s, e);
ExpanderOut expanded = c.ScanTokens().Expand();
ParserOut result = expanded.Parse();

Console.WriteLine(result.CST.ReconstructSource());

e.ReportAll();

File.WriteAllText("json.json", result.CST.ToJson());
