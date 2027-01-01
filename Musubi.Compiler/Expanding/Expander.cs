using System.Collections.Immutable;
using Musubi.Compiler.Exceptions;
using Musubi.Compiler.Scanning;

namespace Musubi.Compiler.Expanding;

public readonly struct ExpanderOut
{
    public readonly List<Token> Tokens = [];

    public required CompilationContext Context { get; init; }

    public ExpanderOut() { }
}

public delegate string FileResolver(string target, string from, out string resolvedTo);

public static class ScannerOutExpandExtension
{
    public static ExpanderOut Expand(
        this ScannerOut input,
        FileResolver? fileResolver = null,
        ImmutableHashSet<string>? includedFrom = null,
        HashSet<string>? alreadyIncluded = null,
        Dictionary<string, List<Token>>? macros = null
    )
    {
        Expander e = new(input, fileResolver, includedFrom, alreadyIncluded, macros);
        return e.Expand();
    }
}

/// <summary>
/// Expands macros and includes
/// </summary>
/// <param name="input">Output from the scanner</param>
/// <param name="fileResolver">function that takes a filepath to a target file and a filepath to the source file and returns the content of the target file</param>
public sealed class Expander(
    ScannerOut input,
    FileResolver? fileResolver = null,
    ImmutableHashSet<string>? includedFrom = null,
    HashSet<string>? alreadyIncluded = null,
    Dictionary<string, List<Token>>? macros = null
) : Consumer<Token>
{
    private readonly FileResolver _fileResolver = fileResolver ?? FileLookup.DefaultFileResolver;
    private readonly ImmutableHashSet<string> _includedFrom = includedFrom ?? [];
    private readonly HashSet<string> _alreadyIncluded = alreadyIncluded ?? [];
    private readonly HashSet<string> _alreadyIncludedInCurrentDoc = [];

    private ErrorLogger errorLogger => input.Context.ErrorLogger;

    protected override List<Token> Source => input.Tokens;

    protected override Token EndOfSourceValue => Source[^1]; // should be the EOF token

    private readonly List<Token> _expanded = [];
    private readonly Dictionary<string, List<Token>> _macros = macros ?? [];

    private readonly List<Trivia> _extraLeadingTrivia = [];

    public ExpanderOut Expand()
    {
        if (_includedFrom.Contains(input.Context.Source.File.FullName))
        {
            throw new CircularIncludeException();
        }

        while (!EndReached())
        {
            Token t = Advance();
            handleToken(t);
        }

        ExpanderOut result = new() { Context = input.Context };
        result.Tokens.AddRange(_expanded);
        return result;
    }

    private void handleToken(Token t)
    {
        switch (t.Type)
        {
            case TokenType.Define:
                handleMacroDefinition(t);
                break;

            case TokenType.Identifier:
                handleIdentifier(t);
                break;

            case TokenType.Include:
                handleInclude(t);
                break;
            case TokenType.IncludeOnce:
                _extraLeadingTrivia.AddRange(t.LeadingTrivia);
                _extraLeadingTrivia.Add(new ExpandedToken(t));
                _extraLeadingTrivia.AddRange(t.TrailingTrivia);
                break;
            default:
                addToken(t);
                break;
        }
    }

    private void handleMacroDefinition(Token t)
    {
        _extraLeadingTrivia.AddRange(t.LeadingTrivia);
        _extraLeadingTrivia.Add(new ExpandedToken(t));
        _extraLeadingTrivia.AddRange(t.TrailingTrivia);

        if (t.LastOnLine)
        {
            errorLogger.AddDiagnostic(t.Range.End, Errors.NewlineInDirective);
            return;
        }

        Token current = Advance();

        _extraLeadingTrivia.AddRange(current.LeadingTrivia);
        _extraLeadingTrivia.Add(new ExpandedToken(current));
        _extraLeadingTrivia.AddRange(current.TrailingTrivia);

        if (current.Type != TokenType.Identifier)
        {
            errorLogger.AddDiagnostic(
                current.Range,
                Errors.UnexpectedToken,
                TokenType.Identifier,
                current.Type
            );
            return;
        }
        string id = (current.Literal as string)!;

        List<Token> content = [];

        while (!current.LastOnLine && Peek().Type != TokenType.EOF)
        {
            current = Advance();
            content.Add(current);

            _extraLeadingTrivia.AddRange(current.LeadingTrivia);
            _extraLeadingTrivia.Add(new ExpandedToken(current));
            _extraLeadingTrivia.AddRange(current.TrailingTrivia);
        }

        if (
            content.FindIndex(t => t.Type is TokenType.Define or TokenType.Include)
            is >= 0
                and int i
        )
        {
            errorLogger.AddDiagnostic(content[i].Range, Errors.TokenNotAllowedInMacro);
            // TODO: check if i should also remove those tokens from the list or if the parser can handle it
        }

        _macros[id] = content;
    }

    private void handleIdentifier(Token t)
    {
        if (_macros.TryGetValue((t.Literal as string)!, out var content))
        {
            content[0] = content[0] with
            {
                LeadingTrivia = [.. t.LeadingTrivia, new BeginMacro((t.Literal as string)!)],
            };
            content[^1] = content[^1] with
            {
                TrailingTrivia = [new EndMacro(), .. t.TrailingTrivia],
            };

            foreach (Token c in content)
            {
                addToken(c with { Range = t.Range });
            }

            return;
        }

        addToken(t);
    }

    private void handleInclude(Token includeToken)
    {
        if (includeToken.LastOnLine)
        {
            // not a full include, don't treat it like one and just emit the #include token
            addToken(includeToken);
            errorLogger.AddDiagnostic(includeToken.Range.End, Errors.NewlineInDirective);
            // skip to safe point and discard this include
            SkipNextIf(t => t.Type is TokenType.Filename);
            return;
        }

        Token filenameToken = Advance();
        List<Token> moduleContent = [];
        List<Trivia> EOFLeadingTrivia = [];

        if (filenameToken.Type != TokenType.Filename)
        {
            // not a full include, don't treat it like one and just emit the #include token
            addToken(includeToken);
            errorLogger.AddDiagnostic(
                filenameToken.Range,
                Errors.UnexpectedToken,
                TokenType.Filename,
                filenameToken.Type
            );
            return;
        }

        string target = (filenameToken.Literal as string)!;

        try
        {
            moduleContent = getModule(target, out EOFLeadingTrivia);
        }
        catch (FileNotFoundException)
        {
            errorLogger.AddDiagnostic(filenameToken.Range, Errors.FileNotFound);
        }
        catch (CircularIncludeException)
        {
            errorLogger.AddDiagnostic(filenameToken.Range, Errors.CircularInclude);
        }
        catch (DuplicateIncludeWarning)
        {
            errorLogger.AddDiagnostic(filenameToken.Range, Errors.DuplicateInclude);
        }

        string lexeme =
            includeToken.Lexeme
            + string.Concat(includeToken.TrailingTrivia.Select(tv => tv.ToString()))
            + filenameToken.Lexeme;

        if (moduleContent.Count == 0)
        {
            // add trivia to next real token since module is empty
            _extraLeadingTrivia.AddRange(includeToken.LeadingTrivia);
            _extraLeadingTrivia.Add(new BeginInclude(target, lexeme));
            _extraLeadingTrivia.Add(new EndInclude());
            _extraLeadingTrivia.AddRange(filenameToken.TrailingTrivia);
        }
        else
        {
            moduleContent[0].LeadingTrivia =
            [
                .. includeToken.LeadingTrivia,
                new BeginInclude(target, lexeme),
                .. moduleContent[0].LeadingTrivia,
            ];
            foreach (Token mt in moduleContent)
            {
                addToken(mt);
            }
            _extraLeadingTrivia.AddRange(EOFLeadingTrivia);
            _extraLeadingTrivia.Add(new EndInclude());
            _extraLeadingTrivia.AddRange(filenameToken.TrailingTrivia);
        }
    }

    private List<Token> getModule(string target, out List<Trivia> extraLeadingTrivia)
    {
        string source = _fileResolver(target, input.Context.Source.Directory, out string fullPath);

        CompilationContext moduleContext = new(
            new MusubiSource(source, new FileInfo(fullPath)),
            errorLogger
        );

        ScannerOut scan = moduleContext.ScanTokens();

        if (
            _alreadyIncluded.Contains(fullPath)
            && scan.Tokens.Any(t => t.Type == TokenType.IncludeOnce)
        )
        {
            if (_alreadyIncludedInCurrentDoc.Contains(fullPath))
            {
                throw new DuplicateIncludeWarning();
            }
            extraLeadingTrivia = [];
            return [];
        }

        List<Token> expanded = scan.Expand(
            _fileResolver,
            _includedFrom.Add(input.Context.Source.File.FullName),
            _alreadyIncluded,
            _macros
        ).Tokens;

        // remove EOF but preserve trivia
        extraLeadingTrivia = expanded[^1].LeadingTrivia;
        expanded.RemoveAt(expanded.Count - 1);

        _alreadyIncluded.Add(fullPath);
        _alreadyIncludedInCurrentDoc.Add(fullPath);
        return expanded;
    }

    private void addToken(Token t)
    {
        _expanded.Add(
            t with
            {
                Index = _expanded.Count,
                LeadingTrivia = [.. _extraLeadingTrivia, .. t.LeadingTrivia],
            }
        );
        _extraLeadingTrivia.Clear();
    }
}
