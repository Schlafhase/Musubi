using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Musubi.Compiler.Scanning;

namespace Musubi.Compiler.CST
{
    public abstract record CSTNode
    {
        public string Id = Guid.NewGuid().ToString().Replace("-", "");
        public string? DebugIdentifier;

        public required Token Start { get; set; }
        public required int StartIndex { get; set; }
        public required Token End { get; set; }
        public required int EndIndex { get; set; }

        public string GetStringRepresentation(bool pretty = false, int indent = 0)
        {
            StringBuilder sb = new();
            sb.Append(new string(' ', indent));
            sb.Append(GetType().Name);
            if (this is ICSTDataNode dataNode)
            {
                sb.Append($"[{dataNode.BoxedData}]");
            }
            if (this is CSTNonLeaf nonLeaf)
            {
                sb.Append('(');
                if (pretty)
                {
                    sb.AppendLine();
                }
                foreach (CSTNode child in nonLeaf.Children)
                {
                    sb.Append(child.GetStringRepresentation(pretty, pretty ? indent + 1 : 0));
                }
                sb.Append(new string(' ', indent));
                sb.Append(')');
            }
            if (pretty)
            {
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public string ToJson(int indent = 0)
        {
            StringBuilder sb = new();
            sb.Append(new string(' ', indent));
            sb.AppendLine("{");
            indent++;

            sb.Append(new string(' ', indent));
            sb.AppendLine($"\"type\": \"{GetType().Name}\",");

            if (this is ICSTDataNode dn)
            {
                sb.Append(new string(' ', indent));
                sb.AppendLine($"\"data\": \"{dn.BoxedData}\",");
            }

            if (this is Definition { Fixity: { } fixity })
            {
                sb.Append(new string(' ', indent));
                sb.AppendLine($"\"associativity\": \"{fixity.Associativity}\",");
                sb.Append(new string(' ', indent));
                sb.AppendLine($"\"bindingPrecedence\": \"{fixity.BindingPrecedence}\",");
            }

            if (this is CSTNonLeaf nonLeaf)
            {
                sb.Append(new string(' ', indent));
                sb.AppendLine("\"children\": [");
                foreach (CSTNode child in nonLeaf.Children)
                {
                    sb.Append(child.ToJson(indent + 1));
                    sb.AppendLine(",");
                }
                sb.Remove(sb.Length - 2, 1);
                sb.Append(new string(' ', indent));
                sb.AppendLine("],");
            }

            JsonSerializerOptions opts = new();
            opts.Converters.Add(new JsonStringEnumConverter());

            sb.Append(new string(' ', indent));
            sb.AppendLine($"\"start\": {JsonSerializer.Serialize(Start, opts)},");

            sb.Append(new string(' ', indent));
            sb.AppendLine($"\"end\": {JsonSerializer.Serialize(End, opts)},");

            indent--;
            sb.Append(new string(' ', indent));
            sb.Append('}');

            return sb.ToString();
        }

        public string ReconstructSource()
        {
            int includeDepth = 0;
            int macroDepth = 0;
            return ReconstructSource(ref includeDepth, ref macroDepth);
        }

        public string ReconstructSource(ref int includeDepth, ref int macroDepth)
        {
            StringBuilder sb = new();

            if (this is SyntaxError)
            {
                throw new InvalidOperationException(
                    "Source has syntax errors. CST is not complete"
                );
            }

            if (this is CSTNonLeaf nl)
            {
                foreach (CSTNode child in nl.Children)
                {
                    sb.Append(child.ReconstructSource(ref includeDepth, ref macroDepth));
                }
                return sb.ToString();
            }

            void handleTrivia(Trivia t, ref int includeDepth, ref int macroDepth)
            {
                switch (t)
                {
                    case BeginInclude:
                        includeDepth++;
                        break;
                    case EndInclude:
                        includeDepth--;
                        break;
                    case BeginMacro:
                        macroDepth++;
                        break;
                    case EndMacro:
                        macroDepth--;
                        break;
                }
            }

            if (Start.Range == End.Range)
            {
                foreach (Trivia lt in Start.LeadingTrivia)
                {
                    if (includeDepth == 0 && macroDepth == 0)
                    {
                        sb.Append(lt.ToString());
                    }
                    handleTrivia(lt, ref includeDepth, ref macroDepth);
                }
                if (includeDepth == 0 && macroDepth == 0)
                {
                    sb.Append(Start.Lexeme);
                }
                foreach (Trivia tt in Start.TrailingTrivia)
                {
                    if (includeDepth == 0 && macroDepth == 0)
                    {
                        sb.Append(tt.ToString());
                    }
                    handleTrivia(tt, ref includeDepth, ref macroDepth);
                }
                return sb.ToString();
            }

            throw new InvalidOperationException(
                $"Node with no children must be leaf node (start = end). Node was: {ToJson()}"
            );
        }
    }
}
