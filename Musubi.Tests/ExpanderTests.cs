using System.Text;
using Musubi.Compiler;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Scanning;

namespace Musubi.Tests;

[TestFixture]
public class ExpanderTests()
{
    private ErrorLogger _errors;

    [SetUp]
    public void SetUp()
    {
        _errors = new();
    }

    private ExpanderOut getResult(string source, string filename)
    {
        MusubiSource s = new(source, new FileInfo(filename));
        CompilationContext c = new(s, _errors);
        return c.ScanTokens().Expand(fileResolver);
    }

    [Test]
    public void TestDirectives()
    {
        ExpanderOut result = getResult(SharedValues.DirectivesSource, "diretives.mbi");

        TokenType[] expected =
        [
            TokenType.IncludeOnce,
            //
            // inside basic.mbi
            TokenType.Let,
            TokenType.Identifier,
            TokenType.Definition,
            TokenType.Number,
            TokenType.In,
            //
            //
            TokenType.Define,
            TokenType.Identifier,
            TokenType.String,
            //
            TokenType.Identifier,
            // expanded from "->"
            TokenType.String,
            //
            TokenType.IncludeOnce,
            TokenType.EOF,
        ];

        Assert.That(result.Tokens.Select(t => t.Type), Is.EqualTo(expected));
        List<Trivia> allTrivia = [.. result.Tokens.SelectMany(t => t.LeadingTrivia)];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                allTrivia.OfType<BeginInclude>().Select(i => i.IncludedFile),
                Has.Member("basic.mbi")
            );
            Assert.That(allTrivia.OfType<BeginMacro>().Select(i => i.MacroName), Has.Member("->"));
        }
    }

    [Test]
    public void TestNestedInclude()
    {
        ExpanderOut result = getResult(SharedValues.NestedIncludeSource, "nestedInclude.mbi");

        TokenType[] expected =
        [
            // inside nested.mbi
            // inside nested2.mbi
            TokenType.String, // "hello"
            TokenType.Identifier, // @
            TokenType.Define,
            TokenType.Identifier, // world
            TokenType.String, // "world"
            //
            //
            //
            TokenType.String, // "world" from macro 'world'
            //
            TokenType.EOF,
        ];

        Assert.That(result.Tokens.Select(t => t.Type), Is.EqualTo(expected));
    }

    [Test]
    public void TestCircularInclude()
    {
        ExpanderOut result = getResult(
            fileResolver("circular1.mbi", "", out string resolvedTo),
            resolvedTo
        );

        TokenType[] expected =
        [
            //
            //
            //
            TokenType.EOF,
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Tokens.Select(t => t.Type), Is.EqualTo(expected));
            Assert.That(result.Context.ErrorLogger.HasErrors);
            Assert.That(result.Context.ErrorLogger.Items, Has.Count.EqualTo(1));
        }
        Assert.That(result.Context.ErrorLogger.Items[0].Kind, Is.EqualTo(Errors.CircularInclude));
    }

    [Test]
    public void TestIncludeOnce()
    {
        ExpanderOut result = getResult(
            """
            #include once.mbi #include once.mbi
            #include includingOnce.mbi
            """,
            "testOnce.mbi"
        );

        TokenType[] expected =
        [
            TokenType.IncludeOnce,
            TokenType.Identifier, // something
            //
            //
            TokenType.Identifier, // somethingElse
            //
            TokenType.EOF,
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Tokens.Select(t => t.Type), Is.EqualTo(expected));
            Assert.That(result.Context.ErrorLogger.Items, Has.Count.EqualTo(1));
        }
        Assert.That(result.Context.ErrorLogger.Items[0].Kind, Is.EqualTo(Errors.DuplicateInclude));
    }

    [Test]
    public void TestNewlineAfterDirectives()
    {
        ExpanderOut result1 = getResult(
            """
            #define
            bla blibb

            #include
            blubb.mbi
            0
            """,
            "newlinestuff.mbi"
        );

        TokenType[] expected1 =
        [
            TokenType.Define,
            TokenType.Identifier,
            TokenType.Identifier,
            //
            TokenType.Include,
            TokenType.Number,
            TokenType.EOF,
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result1.Tokens.Select(t => t.Type), Is.EqualTo(expected1));
            Assert.That(
                from i in result1.Context.ErrorLogger.Items
                select i.Kind,
                Is.EqualTo(new ErrorKind[] { Errors.NewlineInDirective, Errors.NewlineInDirective })
            );
        }
    }

    [Test]
    public void TestRoundtrip()
    {
        ExpanderOut result = getResult(
            SharedValues.BinaryArithmeticsSource,
            "binaryArithmetics.mbim"
        );

        StringBuilder reconstructed = new();

        int includeDepth = 0;
        int macroDepth = 0;

        for (int i = 0; i < result.Tokens.Count; i++)
        {
            Token t = result.Tokens[i];
            foreach (Trivia tv in t.LeadingTrivia)
            {
                if (tv is BeginInclude bi)
                {
                    if (includeDepth == 0 && macroDepth == 0)
                    {
                        reconstructed.Append(bi.ToString());
                    }
                    includeDepth++;
                }
                else if (tv is EndInclude)
                {
                    includeDepth--;
                }
                else if (tv is BeginMacro bm)
                {
                    if (includeDepth == 0 && macroDepth == 0)
                    {
                        reconstructed.Append(bm.ToString());
                    }
                    macroDepth++;
                }
                else if (tv is EndMacro)
                {
                    macroDepth--;
                }
                else if (includeDepth == 0 && macroDepth == 0)
                {
                    reconstructed.Append(tv.ToString());
                }
            }
            if (includeDepth > 0 && macroDepth > 0)
            {
                continue;
            }
            reconstructed.Append(t.Lexeme);
            reconstructed.Append(string.Concat(t.TrailingTrivia.Select(tr => tr.ToString())));
        }

        Assert.That(reconstructed.ToString(), Is.EqualTo(SharedValues.BinaryArithmeticsSource));
    }

    private static string fileResolver(string target, string relativeTo, out string resolvedTo)
    {
        resolvedTo = "/test-stubs/" + target;
        return target switch
        {
            "basic.mbi" => """
                let 
                    x := 2
                in
                """,
            "nested.mbi" => """
                #include nested2.mbi
                """,
            "nested2.mbi" => """
                "hello" @
                #define world "world"
                """,
            "circular1.mbi" => """
                #include circular2.mbi
                """,
            "circular2.mbi" => """
                #include circular1.mbi
                """,
            "once.mbi" => """
                #once
                something
                """,
            "includingOnce.mbi" => """
                #include once.mbi
                somethingElse
                """,
            _ => throw new FileNotFoundException(),
        };
    }
}
