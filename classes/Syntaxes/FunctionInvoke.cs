using System.Text.RegularExpressions;

public partial class FunctionInvocationExpression : ExpressionTemplate
{
    public static new int importance => 1;
    public override object infos { get; set; } = new FunctionInvocationExpressionInfos();
    public List<Value> arguments = new List<Value>();
    public FunctionInvocationExpression(string? line = null, Function? parent = null) : base(line, parent)
    {
        if (line is null)
        {
            return; // Used for creating empty instances
        }
        line = line.Trim();
        if (!IsExpression(line))
        {
            Typer.InternalError("Tried to parse a non-function-invocation expression as function invocation: " + line, 1002, true);
        }

        Match match = ExpressionRegex().Match(line);
        if (match.Success && this.infos is FunctionInvocationExpressionInfos infos)
        {
            infos.functionName = match.Groups[1].Value;
            infos.argumentsRaw = match.Groups[2].Value;
            if (infos.argumentsRaw != "")
            {
                MatchCollection argsMatches = ArgsRegex().Matches(infos.argumentsRaw);
                if (argsMatches.Count == 0)
                {
                    Typer.CodeError("SyntaxError: Invalid function invocation arguments: " + infos.argumentsRaw, 12);
                }
                foreach (Group group in argsMatches)
                {
                    Value val = new Value(group.Value.Trim().TrimEnd(';').Trim(), parent);
                    arguments.Add(val);
                    infos.argumentsVariables.Add(group.Value.Trim().TrimEnd(';').Trim());
                    infos.argumentsValues.Add(val.infos);
                    Program.DebugPrint($"Function argument parsed. Raw: {group.Value.Trim().TrimEnd(';').Trim()}");
                }
            }
            Function? func = Typer.functions.Find(f => f.name == infos.functionName);
            if (func == null)
            {
                func = Typer.ascodeFunctions.Find(f => f.name == infos.functionName);
            }
            if (func is null && parent is not null && parent.name == infos.functionName)
            {
                Typer.CodeError("NameError: Function not found: " + infos.functionName, 36);
            }
            else
            {
                if (func is not null && func.isAsCode)
                {
                    if (parent is null)
                    {
                        Typer.CodeError("Parent function is null: " + infos.functionName, 37);
                    }
                    else
                    {
                        string funcId = Typer.functions.Count.ToString(); // Simple random ID to avoid name clashes
                        Function newFunc = new Function(func.name + funcId, [], false); // Create a new function instance to avoid modifying the original, no arguments because they'll be hardcoded (due to MinLang only supporting integer variables)
                        newFunc.insideCode = func.insideCode;
                        newFunc.lineStart = func.lineStart;
                        if (infos.argumentsVariables.Count != func.functionArgs.Count)
                        {
                            Typer.CodeError($"TypeError: Argument Count in function {func.name} must be {func.functionArgs.Count}, got: {infos.argumentsVariables.Count}", 34);
                        }
                        for (int i = 0; i < func.functionArgs.Count; i++)
                        {
                            FunctionArg arg = func.functionArgs[i];
                            GlobalReplaceVar? existingVar = Typer.globalVars.Find(v => v.name == arg.name);
                            if (arg.type == "LocalVar")
                            {
                                Typer.CodeError("LocalVar cannot be used as function argument in ascode function: " + arg.name, 38);
                            }
                            if (existingVar is not null)
                            {
                                if (existingVar.infos is not null)
                                {
                                    Value newValue = new Value(infos.argumentsVariables[i], parent);
                                    existingVar.infos.value = newValue.infos;
                                    existingVar.value = newValue;
                                    Program.DebugPrint($"Replaced existing global replace var for function argument: {arg.name} with value: {infos.argumentsVariables[i]}");
                                }
                            }
                            else
                            {
                                GlobalReplaceVar argGlobal = new GlobalReplaceVar(null);
                                argGlobal.infos = new GlobalReplaceVar.GlobalReplaceVarInfos()
                                {
                                    name = arg.name,
                                    value = infos.argumentsValues[i],
                                };
                                argGlobal.name = arg.name;
                                argGlobal.value = arguments[i];
                                Typer.globalVars.Add(argGlobal);
                                Program.DebugPrint($"Added global replace var for function argument: {argGlobal.infos.name} with type: {argGlobal.infos.value.type}");
                            }
                        }
                        newFunc.Compile(Typer.expressionTypes);
                        Typer.functions.Add(newFunc);
                        infos.functionName = newFunc.name;
                        infos.argumentsRaw = "";
                        infos.argumentsVariables = [];
                        infos.argumentsValues = [];
                        arguments = [];
                        Program.DebugPrint($"Inlined function {func.name} into {parent.name} as {newFunc.name}");
                        // if (parent.lines.Count > 0)
                        // {
                        //     parent.lines.Insert(parent.lines.Count - 1, funcInvoc);
                        // }
                        // else
                        // {
                        //     parent.lines.Add(funcInvoc);
                        // }
                    }
                }
            }

            Program.DebugPrint($"Function invocation parsed. FunctionName: {infos.functionName}, ArgumentsRaw: {infos.argumentsRaw}");
        }
    }
    public static new bool IsExpression(string line)
    {
        return ExpressionRegex().IsMatch(line);
    }

    public class FunctionInvocationExpressionInfos : ExpressionTemplateInfos
    {
        public string functionName { get; set; } = "Undefined function name";
        public string argumentsRaw = "Undefined arguments raw";
        public List<string> argumentsVariables = [];
        public List<Value.ValueInfos> argumentsValues { get; set; } = [];
    }

    [GeneratedRegex("^([a-zA-Z_]+[a-zA-Z0-9_]*)\\(\\)<(.*)>$")]
    public static new partial Regex ExpressionRegex();

    // Matches argument blocks, handling <% ... %> as a single argument even if it contains semicolons
    [GeneratedRegex(@"(<%.*%>|[^;]+)\s*(;\s*|$)", RegexOptions.Singleline)]
    public static partial Regex ArgsRegex();
}
