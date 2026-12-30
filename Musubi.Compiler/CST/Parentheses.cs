namespace Musubi.Compiler.CST;

public sealed record Parentheses : CSTNonLeaf
{
    public required Keyword LeftParen { get; set; }
    public required CSTNode Body { get; set; }
    public required Keyword RightParen { get; set; }
    public override List<CSTNode> Children => [LeftParen, Body, RightParen];
}
