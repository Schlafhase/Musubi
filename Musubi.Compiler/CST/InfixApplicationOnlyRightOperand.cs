namespace Musubi.Compiler.CST
{
    public record InfixApplicationOnlyRightOperand : CSTNonLeaf, ICSTDataNode<string>
    {
        public required string OperatorName;
        public string Data => OperatorName;

        public required Identifier Operator { get; set; }
        public required CSTNode RightOperand { get; set; }

        public override List<CSTNode> Children => [ Operator, RightOperand];
    }
}
