namespace Musubi.Compiler.CST
{
    public sealed record Definitions : CSTNonLeaf
    {
        private IEnumerable<CSTNode> getChildren()
        {
            for (int i = 0; i < DefinitionNodes.Count; i++)
            {
                yield return DefinitionNodes[i];
                if (i < PunctuationNodes.Count)
                    yield return PunctuationNodes[i];
            }
        }

        public required List<CSTNode> DefinitionNodes { get; set; }
        public required List<Keyword> PunctuationNodes { get; set; }
        public override IEnumerable<CSTNode> Children => getChildren();
    }
}
