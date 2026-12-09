namespace Musubi.Compiler;

public class PrettyList<T>
{
    private readonly List<T> _data = [];
    public PrettyList() {}
    public PrettyList(IEnumerable<T> items) {
        _data = [.. items];
    }
    public override string ToString() => $"{string.Join(", ", _data)}";
    public static implicit operator PrettyList<T>(List<T> items) => new(items);
    public static implicit operator PrettyList<T>(T[] items) => new(items);
}