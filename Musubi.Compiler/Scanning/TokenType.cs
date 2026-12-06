namespace Musubi.Compiler.Scanning
{
    public enum TokenType
    {
        EOF,

        LeftParen,
        RightParen,
        Dot,
        Lambda,
        Definition,
        ListSeparator,

        Identifier,

        // literals
        Number,
        ScottNumber,
        ChurchNumber,
        BinaryNumber,
        String,
        Char,
        Filename,

        // Keywords
        Let,
        In,
        Infix,
        Infixl,
        Infixr,

        // tokens that will get expanded or converted to trivia in the expander
        IncludeOnce,
        Define,
        Include,

        // marker tokens (produced by the expander)
        // TODO: turn these into trivia
        // BeginInclude,
        // EndInclude,
        // BeginMacro,
        // EndMacro,

        // TODO: not implemented:
        Hostcall, // _hostcall [id] [params] // calls a function in the io monad thingy
        Extern, // extern [identifier] // tells the compiler to treat the listed identifiers as defined (for lsp and better diagnostics)
    }
}
