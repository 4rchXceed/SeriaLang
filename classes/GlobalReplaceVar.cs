using System.Text.RegularExpressions;

public partial class GlobalReplaceVar
{
    public string name = "";
    public Value? value;
    public GlobalReplaceVarInfos? infos = null;

    public class GlobalReplaceVarInfos
    {
        public string? name { get; set; } = null;
        public Value.ValueInfos? value { get; set; } = null;
    }

    public static bool IsGlobalReplaceVar(string line)
    {
        return GetRegex().IsMatch(line);
    }

    public GlobalReplaceVar(string? line)
    {
        if (line == null)
        {
            return; // Allow empty constructor for serialization
        }
        Match match = GetRegex().Match(line);
        if (!match.Success)
        {
            Typer.InternalError("Tried to parse a non-global-replace-var line as global replace var: " + line, 1002, true);
        }
        name = match.Groups[2].Value;

        value = new Value(match.Groups[3].Value);
        infos = new GlobalReplaceVarInfos
        {
            name = name,
            value = value.infos
        };
        Program.DebugPrint($"GlobalReplaceVar created. Type: {infos.value.type}, Name: {infos.name}, Value: {infos.value}");
    }

    [GeneratedRegex("^const (.*) \\$([a-zA-Z_]+[a-zA-Z0-9_]*) = (.+)$")]
    public static partial Regex GetRegex();
}