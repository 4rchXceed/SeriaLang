using System.Text.RegularExpressions;

public partial class VariableModificationExpression : ExpressionTemplate
{
    public static new int importance => 1;
    public override object infos { get; set; } = new VariableModificationExpressionInfos();
    public VariableModificationExpression(string line, Function? parent = null) : base(line)
    {
        if (!IsExpression(line))
        {
            Typer.InternalError("Tried to parse a non-variable-modification expression as variable modification: " + line, 1002, true);
        }
        Match match = ExpressionRegex().Match(line);
        if (match.Success && this.infos is VariableModificationExpressionInfos infos)
        {
            string? preProcessed = null;
            if (match.Groups[1].Value.StartsWith("{"))
            {
                preProcessed = new Value(match.Groups[1].Value.Remove(0, 1).TrimEnd('}'), parent).preProcessedValue;
            }
            infos.variableName = preProcessed != null ? preProcessed.ToString() : match.Groups[1].Value;
            infos.functionName = match.Groups[2].Value;
            Value argCountVal = new Value(match.Groups[3].Value, parent);
            Program.DebugPrint($"Parsed argument count value for function modification: {match.Groups[3].Value} as type {argCountVal.type} with preProcessedValue {argCountVal.preProcessedValue}");
            if (argCountVal.type == "Int")
            {
                if (argCountVal.preProcessedValue != null && argCountVal.preProcessedValue != "")
                {
                    infos.argumentCount = int.Parse(argCountVal.preProcessedValue.ToString());
                }
                else
                {
                    Typer.InternalError("Argument count value is null in function modification expression: " + match.Groups[3].Value, 1005, true);
                }
            }
            else
            {
                Typer.CodeError($"TypeError: Argument Count in function {infos.functionName} must be an Int, got: {argCountVal.type}", 25);
            }
        }
        else
        {
            Typer.InternalError("Failed to parse function modification expression: " + line, 1004, true);
        }
    }
    public static new bool IsExpression(string line)
    {
        return ExpressionRegex().IsMatch(line);
    }

    public class VariableModificationExpressionInfos : ExpressionTemplateInfos
    {
        public string? variableName { get; set; } = null;
        public string? functionName { get; set; } = null;
        public int argumentCount { get; set; } = 0;
    }

    [GeneratedRegex("^#::(.*)::(.*)\\(\\)<([0-9]+)>$")]
    public static new partial Regex ExpressionRegex();
}
