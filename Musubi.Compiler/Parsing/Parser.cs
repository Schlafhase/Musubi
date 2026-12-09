using System.Collections.Immutable;
using Musubi.Compiler.CST;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Scanning;

namespace Musubi.Compiler.Parsing;

public readonly struct ParserOut
{
    public required CSTNode CST { get; init; }

    public required CompilationContext Context { get; init; }
}

public static class ExpanderOutParserExtension
{
    public static ParserOut Parse(this ExpanderOut input)
    {
        Parser p = new(input);
        return p.Parse();
    }
}

public class Parser(ExpanderOut input) : Consumer<Token>
{
    protected override List<Token> Source => input.Tokens;
    protected override Token EndOfSourceValue => Source[^1]; // should be the EOF token

    private ErrorLogger errorLogger => input.Context.ErrorLogger;
    private int _start = 0;

    private Token start => Source[_start];
    private Token end => Source[_current - 1];
    private int startIndex => _start;
    private int endIndex => _current - 1;

    public ParserOut Parse()
    {
        CSTNode root = document();
        if (!EndReached())
        {
            errorLogger.AddDiagnostic(
                Peek().Range,
                Errors.UnexpectedToken,
                TokenType.EOF,
                Peek().Type
            );
        }
        return new ParserOut() { Context = input.Context, CST = root };
    }

    private Document document()
    {
        _start = _current;
        CSTNode toplevel = expression();

        Document doc = initNode<Document>();
        doc.Children = [toplevel];
        return doc;
    }

    private CSTNode expression()
    {
        switch (Peek().Type)
        {
            case TokenType.Lambda:
                return lambda();
            case TokenType.Let:
                return letin();
            case TokenType.LeftParen:
            case TokenType.Identifier:
            case TokenType.Number:
            case TokenType.BinaryNumber:
            case TokenType.ScottNumber:
            case TokenType.ChurchNumber:
            case TokenType.Char:
            case TokenType.String:
                return infix();
            default:
                errorLogger.AddDiagnostic(Peek().Range, Errors.ExpectedExpression, Peek().Type);
                return initNode<SyntaxError>();
        }
    }

    private CSTNode atom()
    {
        switch (Peek().Type)
        {
            case TokenType.Identifier:
                Token t = Advance();
                return initNode<Identifier>() with {Name = (string)t.Literal!};
            case TokenType.Number:
            case TokenType.BinaryNumber:
            case TokenType.ScottNumber:
            case TokenType.ChurchNumber:
            case TokenType.Char:
            case TokenType.String:
                return literal();
            case TokenType.LeftParen:
                return parentheses();
            default:
                errorLogger.AddDiagnostic(Peek().Range, Errors.ExpectedExpression, Peek().Type);
                return initNode<SyntaxError>();
        }
    }

    private CSTNode letin()
    {
    }

    private CSTNode parens()
    {
        throw new NotImplementedException();
    }

    private CSTNode lambda()
    {
        throw new NotImplementedException();
    }

    private bool check(params TokenType[] types)
    {
        if (EndReached())
        {
            return types.Contains(TokenType.EOF);
        }
        return types.Contains(Peek().Type);
    }

    private bool expect(params TokenType[] types)
    {
        if (check(types))
        {
            return true;
        }
        errorLogger.AddDiagnostic(Peek().Range, Errors.ExpectedOneOf, types, Peek().Type);
    }

    private T initNode<T>()
        where T : CSTNode
    {
        T ret = Activator.CreateInstance<T>();
        ret.Start = start;
        ret.StartIndex = startIndex;
        ret.End = end;
        ret.EndIndex = endIndex;
        return ret;
    }
}