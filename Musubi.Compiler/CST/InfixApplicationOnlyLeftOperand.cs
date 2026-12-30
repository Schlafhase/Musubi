namespace Musubi.Compiler.CST
{
    public record InfixApplicationOnlyLeftOperand : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string OperatorName;
        public string Data => OperatorName;

        public required Identifier Operator { get; set; }
        public required CSTNode LeftOperand { get; set; }

        public override List<CSTNode> Children => [LeftOperand, Operator];
    }
}