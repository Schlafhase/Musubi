using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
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

/// <summary>
/// Parses a list of tokens after the expanding pass into a concrete syntax tree (CST)
/// </summary>
public class Parser(ExpanderOut input) : Consumer<Token>
{
    protected override List<Token> Source => input.Tokens;
    protected override Token EndOfSourceValue => Source[^1]; // should be the EOF token

    private readonly Dictionary<string, Stack<Fixity?>> _fixity = [];

    private void pushFixity(string name, Fixity? fixity)
    {
        if (_fixity.TryGetValue(name, out Stack<Fixity?>? current))
        {
            current.Push(fixity);
            return;
        }
        Stack<Fixity?> value = [];
        value.Push(fixity);
        _fixity[name] = value;
    }

    private void popFixity(string name)
    {
        if (_fixity.TryGetValue(name, out Stack<Fixity?>? value))
        {
            value.Pop();
        }
    }

    private ErrorLogger errorLogger => input.Context.ErrorLogger;
    private readonly Stack<int> _start = [];

    private Token start => Source[_start.Peek()];
    private Token end => Source[_current - 1];
    private int startIndex => _start.Peek();
    private int endIndex => _current - 1;

    public ParserOut Parse()
    {
        CSTNode root = document();
        if (!EndReached() || Source[_current].Type is not TokenType.EOF)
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
        _start.Push(_current);
        CSTNode toplevel = expression();

        Document doc = initNode<Document>();
        doc.Root = toplevel;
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
                _start.Push(_current);
                return initNode<SyntaxError>();
        }
    }

    private static bool startsAtom(Token t)
    {
        return t.Type
            is TokenType.Identifier
                or TokenType.Number
                or TokenType.BinaryNumber
                or TokenType.ScottNumber
                or TokenType.ChurchNumber
                or TokenType.Char
                or TokenType.String
                or TokenType.LeftParen;
    }

    private CSTNode atom()
    {
        switch (Peek().Type)
        {
            case TokenType.Identifier:
                _start.Push(_current);
                Token t = Advance();
                return initNode<Identifier>() with { Name = (string)t.Literal! };
            case TokenType.Number:
            case TokenType.BinaryNumber:
            case TokenType.ScottNumber:
            case TokenType.ChurchNumber:
            case TokenType.Char:
            case TokenType.String:
                return literal();
            case TokenType.LeftParen:
                return parens();
            default:
                _start.Push(_current);
                errorLogger.AddDiagnostic(Peek().Range, Errors.ExpectedExpression, Peek().Type);
                return initNode<SyntaxError>();
        }
    }

    // NOTE: this hint is a bug in roslyn
#pragma warning disable CA1859 // Use concrete types when possible for improved performance
    private CSTNode letin()
    {
        _start.Push(_current); // for the Let-in node
        if (!expect(TokenType.Let))
        {
            return initNode<SyntaxError>();
        }

        _start.Push(_current - 1);
        Keyword letKeyword = initNode<Keyword>();

        List<CSTNode> definitions = [];
        List<Keyword> punctuation = [];

        _start.Push(_current); // for the Definitions node
        while (!check(TokenType.EOF) && Previous().Type != TokenType.In)
        {
            definitions.Add(definition());
            _start.Push(_current);
            expect(TokenType.ListSeparator, TokenType.In);
            punctuation.Add(initNode<Keyword>());

            if (check(TokenType.In))
            {
                Advance();
                // genuinely what the flip is this spagehtti code 😭
                goto inNotInPunctuation;
            }
        }

        if (punctuation.Count > 0)
        {
            punctuation.RemoveAt(punctuation.Count - 1);
        }

        inNotInPunctuation:

        if (Previous().Type != TokenType.In)
        {
            _start.Pop();
            return initNode<SyntaxError>();
        }

        _start.Push(_current - 1);
        Keyword inKeyword = initNode<Keyword>();

        if (definitions.Count == 0)
        {
            errorLogger.AddDiagnostic(
                Peek(-2).Range.Start.To(Peek(-1).Range.End),
                Errors.EmptyLetIn
            );
        }

        Definitions definitionsNode = initNode<Definitions>() with
        {
            DefinitionNodes = definitions,
            PunctuationNodes = punctuation,
        };
        // remove the `in` Keyword
        definitionsNode.End = Source[_current - 2];
        definitionsNode.EndIndex = _current - 2;

        CSTNode body = expression();
        foreach (CSTNode child in definitions)
        {
            if (child is Definition def)
            {
                popFixity(def.Name);
            }
        }

        LetIn ret = initNode<LetIn>();

        return ret with
        {
            LetToken = letKeyword,
            Definitions = definitionsNode,
            InToken = inKeyword,
            Body = body,
        };
    }

    private CSTNode definition()
    {
        _start.Push(_current);
        void skipToSafe()
        {
            while (!check(TokenType.EOF, TokenType.In, TokenType.ListSeparator))
            {
                Advance();
            }
        }

        Token first = Peek();
        Fixity? fixity = null;
        Keyword? infixToken = null;
        NumberLiteral? bindingPrecedenceToken = null;

        if (check(TokenType.Infix, TokenType.Infixl, TokenType.Infixr))
        {
            _start.Push(_current);
            Advance();
            infixToken = initNode<Keyword>();

            if (!expect(TokenType.Number))
            {
                skipToSafe();
                return initNode<SyntaxError>();
            }

            int precedence = (int)Previous().Literal!;

            _start.Push(_current - 1);
            bindingPrecedenceToken = initNode<NumberLiteral>() with { Value = precedence };

            fixity = new()
            {
                BindingPrecedence = precedence,
                Associativity = first.Type switch
                {
                    TokenType.Infix => Associativity.None,
                    TokenType.Infixl => Associativity.Left,
                    TokenType.Infixr => Associativity.Right,
                    _ => throw new InvalidOperationException(
                        "first token was not of infix type. this shouldn't happen in this branch"
                    ),
                },
            };
        }
        if (!expect(TokenType.Identifier))
        {
            skipToSafe();
            return initNode<SyntaxError>();
        }

        string name = (string)Previous().Literal!;

        _start.Push(_current - 1);
        Identifier identifierToken = initNode<Identifier>() with { Name = name };

        _start.Push(_current);
        if (!expect(TokenType.Definition))
        {
            _start.Pop();
            skipToSafe();
            return initNode<SyntaxError>();
        }
        Keyword definitionToken = initNode<Keyword>();

        // if no `:=` is found, try parsing the body anyways
        CSTNode body = expression();
        pushFixity(name, fixity);
        return initNode<Definition>() with
        {
            Name = name,
            InfixKeyword = infixToken,
            BindingPrecedence = bindingPrecedenceToken,
            Identifier = identifierToken,
            DefinitionToken = definitionToken,
            Body = body,
        };
    }
#pragma warning restore CA1859 // Use concrete types when possible for improved performance

    private CSTNode infix(int minBindingPrecedence = 0)
    {
        int start = _current;
        CSTNode left = application();

        // check if next token is an infix operator
        while (
            isInfix(Peek(), out Fixity? fixity) && fixity.BindingPrecedence >= minBindingPrecedence
        )
        {
            // code is like `(a +)`, paren-body handles this
            if (Peek(1).Type == TokenType.RightParen)
            {
                break;
            }

            _start.Push(_current);
            Token op = Advance();
            Identifier opId = initNode<Identifier>() with { Name = (string)op.Literal! };

            bool last = check(TokenType.Lambda, TokenType.Let);

            int nextMinBindingPrecedence = fixity.Associativity switch
            {
                Associativity.Right => fixity.BindingPrecedence,
                Associativity.Left => fixity.BindingPrecedence + 1,
                Associativity.None => fixity.BindingPrecedence + 1,
                _ => throw new NotImplementedException(),
            };

            CSTNode right = last ? expression() : infix(nextMinBindingPrecedence);

            _start.Push(start);
            left = initNode<InfixApplication>() with
            {
                LeftOperand = left,
                Operator = opId,
                RightOperand = right,
                OperatorName = (string)op.Literal!,
            };

            if (last)
            {
                break;
            }

            // check for non-associative operator chaining
            if (
                fixity.Associativity == Associativity.None
                && isInfix(Peek(), out Fixity? nextFixity)
                && nextFixity.BindingPrecedence == fixity.BindingPrecedence
                && nextFixity.Associativity == Associativity.None
            )
            {
                // emit error but continue parsing the infix expression anyways since the parser doesn't care about evaluation order
                errorLogger.AddDiagnostic(Peek().Range, Errors.NonAssociativeOperatorChaining);
            }
        }
        return left;
    }

    private bool isInfix(Token t, [NotNullWhen(true)] out Fixity? fixity)
    {
        if (
            t.Type == TokenType.Identifier
            && _fixity.TryGetValue((string)t.Literal!, out Stack<Fixity?>? fixityStack)
            && fixityStack.Count > 0
            && fixityStack.Peek() is not null
        )
        {
            fixity = fixityStack.Peek()!;
            return true;
        }
        fixity = null;
        return false;
    }

    private CSTNode application()
    {
        int start = _current;
        if (isInfix(Peek(), out _) && startsAtom(Peek(1)))
        {
            errorLogger.AddDiagnostic(Peek().Range, Errors.OperatorMissingLeftOperand);
        }

        CSTNode f = atom();

        while (
            (startsAtom(Peek()) || check(TokenType.Lambda, TokenType.Let))
            && !isInfix(Peek(), out _)
        )
        {
            _start.Push(start);
            CSTNode arg;
            if (check(TokenType.Lambda, TokenType.Let))
            {
                arg = expression();
                f = initNode<Application>() with { Function = f, Argument = arg };
                break;
            }
            arg = atom();
            f = initNode<Application>() with { Function = f, Argument = arg };
        }
        return f;
    }

    private Parentheses parens()
    {
        _start.Push(_current);

        _start.Push(_current);
        expect(TokenType.LeftParen);
        Keyword leftParen = initNode<Keyword>();

        CSTNode body = parenBody();

        _start.Push(_current);
        expect(TokenType.RightParen);
        Keyword rightParen = initNode<Keyword>();

        return initNode<Parentheses>() with
        {
            LeftParen = leftParen,
            Body = body,
            RightParen = rightParen,
        };
    }

    private CSTNode parenBody()
    {
        _start.Push(_current);
        if (isInfix(Peek(), out _))
        {
            _start.Push(_current);
            Token opOnlyRight = Advance();
            Identifier opRightId = initNode<Identifier>() with
            {
                Name = (string)opOnlyRight.Literal!,
            };

            if (Peek().Type == TokenType.RightParen)
            {
                return initNode<Identifier>() with { Name = (string)opOnlyRight.Literal! };
            }

            CSTNode body = expression();
            return initNode<InfixApplicationOnlyRightOperand>() with
            {
                OperatorName = (string)opOnlyRight.Literal!,
                Operator = opRightId,
                RightOperand = body,
            };
        }

        CSTNode left = expression();

        if (!check(TokenType.RightParen, TokenType.Identifier))
        {
            errorLogger.AddDiagnostic(
                Peek().Range,
                Errors.ExpectedOneOf,
                new TokenType[] { TokenType.RightParen, TokenType.Identifier },
                Peek().Type
            );
            return initNode<SyntaxError>();
        }

        if (Peek().Type == TokenType.RightParen)
        {
            _start.Pop();
            return left;
        }

        _start.Push(_current);
        Token opOnlyLeft = Advance();
        Identifier opLeftId = initNode<Identifier>();

        return initNode<InfixApplicationOnlyLeftOperand>() with
        {
            OperatorName = (string)opOnlyLeft.Literal!,
            Operator = opLeftId,
            LeftOperand = left,
        };
    }

    private CSTNode lambda()
    {
        _start.Push(_current);
        if (!expect(TokenType.Lambda))
        {
            return initNode<SyntaxError>();
        }
        _start.Push(_current - 1);
        Keyword lambdaKW = initNode<Keyword>();

        if (!expect(TokenType.Identifier))
        {
            return initNode<SyntaxError>();
        }

        string capturedName = (string)Previous().Literal!;
        _start.Push(_current - 1);
        Identifier capturedId = initNode<Identifier>() with { Name = capturedName };

        if (!expect(TokenType.Dot))
        {
            return initNode<SyntaxError>();
        }

        _start.Push(_current - 1);
        Keyword dotKW = initNode<Keyword>();

        CSTNode body = expression();
        return initNode<Lambda>() with
        {
            CapturedVariable = capturedName,
            LambdaToken = lambdaKW,
            Captured = capturedId,
            DotToken = dotKW,
            Body = body,
        };
    }

    private CSTNode literal()
    {
        _start.Push(_current);
        Token t = Advance();
        object? value = t.Literal;
        switch (t.Type)
        {
            case TokenType.Number:
                return initNode<NumberLiteral>() with
                {
                    Value = (int)value!,
                    Encoding = NumeralEncoding.Binary,
                };
            case TokenType.ScottNumber:
                return initNode<NumberLiteral>() with
                {
                    Value = (int)value!,
                    Encoding = NumeralEncoding.Scott,
                };
            case TokenType.ChurchNumber:
                return initNode<NumberLiteral>() with
                {
                    Value = (int)value!,
                    Encoding = NumeralEncoding.Church,
                };
            case TokenType.BinaryNumber:
                return initNode<NumberLiteral>() with
                {
                    Value = (int)value!,
                    Encoding = NumeralEncoding.Binary,
                };
            case TokenType.Char:
                return initNode<CharLiteral>() with { Value = (char)value! };
            case TokenType.String:
                return initNode<StringLiteral>() with { Value = (string)value! };
            default:
                errorLogger.AddDiagnostic(
                    t.Range,
                    Errors.ExpectedOneOf,
                    new TokenType[]
                    {
                        TokenType.Number,
                        TokenType.ScottNumber,
                        TokenType.ChurchNumber,
                        TokenType.BinaryNumber,
                        TokenType.Char,
                        TokenType.String,
                    },
                    t.Type
                );
                return initNode<SyntaxError>();
        }
    }

    private bool check(params TokenType[] types)
    {
        if (EndReached())
        {
            return types.Contains(TokenType.EOF);
        }
        return types.Contains(Peek().Type);
    }

    private bool expect(TokenType type)
    {
        if (check(type))
        {
            Advance();
            return true;
        }
        errorLogger.AddDiagnostic(Peek().Range, Errors.UnexpectedToken, type, Peek().Type);
        return false;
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
        _start.Pop();
        ret.End = end;
        ret.EndIndex = endIndex;
        return ret;
    }
}
