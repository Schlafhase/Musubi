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

    private readonly Dictionary<string, Stack<Fixity?>> _fixity = [];

    private void pushFixity(string name, Fixity? fixity){
        if (_fixity.TryGetValue(name, out Stack<Fixity?>? current))
        {
            current.Push(fixity);
        }
        Stack<Fixity?> value = [];
        value.Push(fixity);
        _fixity[name] = value;
    }

    private void popFixity(string name)
    {
        if (_fixity.ContainsKey(name))
        {
            _fixity[name].Pop();
        }
    }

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
        if (!expect(TokenType.Let))
        {
            return initNode<SyntaxError>();
        }
        Token let = Previous();

        List<CSTNode> definitions = [];

        while (!check(TokenType.EOF) && Previous().Type != TokenType.In)
        {
            definitions.Add(definition());
            expect(TokenType.ListSeparator, TokenType.In);
        }
        if (!expect(TokenType.In))
        {
            return initNode<SyntaxError>();
        }
        if (definitions.Count == 0)
        {
            errorLogger.AddDiagnostic(Peek(-2).Range.Start.To(Peek(-1).Range.End), Errors.EmptyLetIn);
        }
        CSTNode body = expression();
        foreach (CSTNode child in definitions)
        {
            if (child is Definition def)
            {
                popFixity(def.Name);
            }
        }
        return new LetIn()
        {
            Start = let,
            StartIndex = let.Index,
            End = Previous(),
            EndIndex = endIndex,
            Children = [initNode<Definitions>() with { Children = definitions}, body]
        };
    }

    private CSTNode definition()
    {
        void skipToSafe()
        {
            while (!check(TokenType.EOF, TokenType.In, TokenType.ListSeparator))
            {
                Advance();
            }
        }
        Token first = Peek();
        Fixity? fixity = null;
        if (check(TokenType.Infix, TokenType.Infixl, TokenType.Infixr))
        {
            Advance();
            if (!expect(TokenType.Number))
            {
                skipToSafe();
                return initNode<SyntaxError>();
            }
            int precedence = (int)Previous().Literal!;
            fixity = new()
            {
                BindingPrecedence = precedence,
                Associativity = first.Type switch
                {
                    TokenType.Infix => Associativity.None,
                    TokenType.Infixl => Associativity.Left,
                    TokenType.Infixr => Associativity.Right,
                    _ => throw new InvalidOperationException("first token was not of infix type. this shouldn't happen in this branch")
                }
            };
        }
        if (!expect(TokenType.Identifier))
        {
            skipToSafe();
            return initNode<SyntaxError>();
        }
        string name = (string)Previous().Literal!;
        expect(TokenType.Definition);
        // if no `:=` is found, try parsing the body anyways
        CSTNode body = expression();
        pushFixity(name, fixity);
        return initNode<Definition>() with { Name = name, Children = [body]};
    }

    private CSTNode infix(int minBindingPrecedence = 0)
    {
        CSTNode left = application();
        CSTNode full = left;
        while (
                check(TokenType.Id)
              )
        return full;
    }

    private CSTNode parens()
    {
        expect(TokenType.LeftParen);
        CSTNode body = parenBody();
        expect(TokenType.RightParen);
        return initNode<Parentheses>() with { Children = [body]};
    }

    private CSTNode parenBody()
    {
        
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
            Advance();
            return true;
        }
        errorLogger.AddDiagnostic(Peek().Range, Errors.ExpectedOneOf, types, Peek().Type);
        return false;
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