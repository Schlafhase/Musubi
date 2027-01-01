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
    }
}
