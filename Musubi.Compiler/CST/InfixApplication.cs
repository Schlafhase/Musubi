namespace Musubi.Compiler.CST
{
    public record InfixApplication : CSTNonLeaf, ICSTDataNode<string> { 
        public required string OperatorName;
        public string Data => OperatorName;
    }
}