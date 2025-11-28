public class Context
{
    public string file = "<eval>";
    public int _line = 0;
    public int Line
    {
        get => _line;
        set
        {
            _line = value;
            if (Program.filesWithLines.ContainsKey(file))
            {
                var tuple = Program.filesWithLines[file];
                Program.filesWithLines[file] = (value + 1, tuple.Item2);
            }
        }
    }
    public string function = "<global>";
    public List<string> insideBlockCode = new List<string>();
    public string lineCode = "";
}