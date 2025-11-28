using System.Text.RegularExpressions;

public partial class LocalVariableExpression : ExpressionTemplate
{
    public static new int importance => 1;
    public override object infos { get; set; } = new LocalVariableExpressionInfos();
    public LocalVariableExpression(string line, Function? parent = null) : base(line, parent)
    {
        if (!IsExpression(line))
        {
            Typer.InternalError("Tried to parse a non-local-variable expression as local variable: " + line, 1002, true);
        }
        Match normalMatch = ExpressionRegex().Match(line);
        Match globalAsNameMatch = GlobalVarAsLocalName().Match(line);
        if (globalAsNameMatch.Success)
        {
            if (globalAsNameMatch.Success && this.infos is LocalVariableExpressionInfos infos2)
            {
                infos2.type = globalAsNameMatch.Groups[1].Value;
                infos2.name = new Value(globalAsNameMatch.Groups[2].Value, parent).infos.preProcessedValue; // Use the exact name from the global variable list to avoid case sensitivity issues
                infos2.initialValue = new Value(globalAsNameMatch.Groups[3].Value, parent).infos;
                if (infos2.name != null)
                {
                    Typer.variables.Add(infos2.name);
                }
                Typer.localVariables.Add(infos2);
            }
            else
            {
                Typer.InternalError("Failed to parse local variable expression: " + line, 1003, true);
            }
        }
        else if (normalMatch.Success && this.infos is LocalVariableExpressionInfos infos)
        {
            infos.type = normalMatch.Groups[1].Value;
            infos.name = normalMatch.Groups[2].Value;
            infos.initialValue = new Value(normalMatch.Groups[3].Value, parent).infos;
            Program.DebugPrint($"Local variable parsed. Type: {infos.type}, Name: {infos.name}, InitialValue: {infos.initialValue.type} ({infos.initialValue.preProcessedValue ?? infos.initialValue.localVarName})");
            Typer.variables.Add(infos.name);
            Typer.localVariables.Add(infos);
        }
    }
    public static new bool IsExpression(string line)
    {
        return ExpressionRegex().IsMatch(line) || GlobalVarAsLocalName().IsMatch(line);
    }

    public class LocalVariableExpressionInfos : ExpressionTemplateInfos
    {
        public Value.ValueInfos? initialValue { get; set; } = null;
        public string? type { get; set; } = null;
        public string? name { get; set; } = null;
    }

    [GeneratedRegex("^([^\n ]*)\\s+([^\n ]*)\\s*=\\s*(.*)$")]
    public static new partial Regex ExpressionRegex();
    [GeneratedRegex("^([^\n ]*)\\s+{(.*)}\\s*=\\s*(.*)$")]
    public static partial Regex GlobalVarAsLocalName();
}
