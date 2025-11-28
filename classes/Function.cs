
using System.Reflection;

public class Function
{

    public List<string> insideCode = new List<string>();
    public string name;
    public List<ExpressionTemplate> lines = new List<ExpressionTemplate>();
    public int lineStart = 0;
    public List<FunctionArg> functionArgs = new List<FunctionArg>();
    public FunctionInfos? infos = null;
    public bool isAsCode = false;
    public List<string>? flags = null; // e.g. ["loop"]
    public Function(string name, List<FunctionArg> functionArgs, bool isAsCode = false, List<string>? flags = null)
    {
        this.name = name;
        this.functionArgs = functionArgs;
        this.isAsCode = isAsCode;
        this.flags = flags;
    }

    public List<object> GetLinesSerializable()
    {
        List<object> serializedLines = new List<object>();
        foreach (ExpressionTemplate line in lines)
        {
            if (line.infos is not null)
            {
                if (line.infos is ExpressionTemplate.ExpressionTemplateInfos infos)
                {
                    infos.expressionType = line.GetType().Name;
                }
            }
            serializedLines.Add(line.infos!);
        }
        return serializedLines;
    }

    public class FunctionInfos
    {
        public string? name { get; set; } = null;
        public List<FunctionArg.FunctionArgInfos>? functionArgs { get; set; } = null;
        public List<object>? lines { get; set; } = null;
        public int lineStart = 0;
        public bool isAsCode { get; set; } = false;
        public List<string>? flags { get; set; } = null;
    }

    public void Compile(List<Type> expressions)
    {
        GlobalReplaceVar? selfVar = Typer.globalVars.Find(v => v.name == "self");
        FunctionInvocationExpression.FunctionInvocationExpressionInfos selfFunctionInvocation = new FunctionInvocationExpression.FunctionInvocationExpressionInfos
        {
            functionName = name,
            argumentsValues = [], // No arguments for self
        };
        Value selfVal = new Value(null);
        selfVal.type = "CodeBlock";
        selfVal.functionInvocation = selfFunctionInvocation;
        selfVal.infos = new Value.ValueInfos()
        {
            type = "CodeBlock",
            localVarName = "self",
            isFunctionRawCode = false,
            functionInvocation = selfFunctionInvocation,
        };

        if (selfVar is null)
        {
            selfVar = new GlobalReplaceVar(null);
            selfVar.name = "self";
            selfVar.value = selfVal;
            selfVar.infos = new GlobalReplaceVar.GlobalReplaceVarInfos()
            {
                name = "self",
                value = selfVal.infos,
            };
            Typer.globalVars.Add(selfVar);
        }
        else
        {
            selfVar.infos = new GlobalReplaceVar.GlobalReplaceVarInfos()
            {
                name = "self",
                value = selfVal.infos,
            }; // Update infos
            selfVar.value = selfVal; // Update value
        }
        Program.DebugPrint($"Compiling function: {name} starting at line {lineStart} with {insideCode.Count} lines.");
        for (int lineNumber = 0; lineNumber < insideCode.Count; lineNumber++)
        {
            string line = insideCode[lineNumber];
            Typer.currentContext.lineCode = line;
            Typer.currentContext.Line = lineNumber + lineStart;
            bool expressionFound = false;
            Dictionary<Type, int> expressionFounds = new Dictionary<Type, int>();

            foreach (Type expression in expressions)
            {
                if (typeof(ExpressionTemplate).IsAssignableFrom(expression))
                {
                    MethodInfo? method = expression.GetMethod("IsExpression", BindingFlags.Public | BindingFlags.Static);
                    if (method == null)
                    {
                        Typer.InternalError("Expression does not have IsExpression method: " + expression.Name, 1003, true);
                        return; // To please the compiler
                    }
                    bool isExpression = (bool)method.Invoke(null, [line])!;
                    if (isExpression && !(expression.GetProperty("doNotAddToLines", BindingFlags.Public | BindingFlags.Instance)?.GetValue(Activator.CreateInstance(expression, [line, this])) is bool doNotAdd && doNotAdd))
                    {
                        int importance = expression.GetProperty("importance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is int val ? val : 0;
                        Program.DebugPrint($"Expression match found: {expression.Name} with importance {importance} for line: {line}");
                        expressionFounds.Add(expression, importance);
                    }
                }
                else
                {
                    Typer.InternalError("Expression is not an ExpressionTemplate: " + expression.Name, 1001);
                }
            }
            if (expressionFounds.Count > 1)
            {
                int highestImportance = -1;
                Type? bestExpression = null;
                foreach (var expr in expressionFounds)
                {
                    if (expr.Value > highestImportance)
                    {
                        highestImportance = expr.Value;
                        bestExpression = expr.Key;
                    }
                }
                if (bestExpression != null)
                {
                    object? instance = Activator.CreateInstance(bestExpression, [line, this]);
                    if (instance is ExpressionTemplate expressionTemplate)
                    {
                        lines.Add(expressionTemplate);
                        expressionFound = true;
                        Program.DebugPrint($"Multiple expression matches found. Selected {bestExpression.Name} with highest importance {highestImportance} for line: {line}");
                    }
                    else
                    {
                        Typer.InternalError("Failed to create instance of ExpressionTemplate: " + instance?.GetType().Name, 1002);
                    }
                }
            }
            else
            {
                if (expressionFounds.Count == 1)
                {
                    Type bestExpression = expressionFounds.Keys.First();
                    object? instance = Activator.CreateInstance(bestExpression, [line, this]);
                    if (instance is ExpressionTemplate expressionTemplate)
                    {
                        if (instance is not null && !(instance as ExpressionTemplate)!.doNotAddToLines)
                        {
                            lines.Add(expressionTemplate);
                        }
                        expressionFound = true;
                        Program.DebugPrint($"Expression match found. Selected {bestExpression.Name} for line: {line}");
                    }
                    else
                    {
                        Typer.InternalError("Failed to create instance of ExpressionTemplate: " + instance?.GetType().Name, 1002);
                    }
                }
            }
            if (!expressionFound)
            {
                Typer.CodeError("Unknown expression found in function (No match, please refer to the documentation)", 21);
            }
        }
        List<FunctionArg.FunctionArgInfos> functionArgInfos = new List<FunctionArg.FunctionArgInfos>();
        foreach (FunctionArg arg in functionArgs)
        {
            var localVarInfo = new LocalVariableExpression.LocalVariableExpressionInfos
            {
                type = arg.type,
                name = arg.name,
                initialValue = new Value.ValueInfos
                {
                    type = arg.type,
                    preProcessedValue = "0", // Default initial value
                }
            };
            if (localVarInfo != null)
            {
                Typer.localVariables.Add(localVarInfo);
            }
            functionArgInfos.Add(arg.infos);
        }
        infos = new FunctionInfos
        {
            name = name,
            functionArgs = functionArgInfos,
            lines = GetLinesSerializable(),
            lineStart = lineStart,
            isAsCode = isAsCode,
            flags = flags,
        };
        Program.DebugPrint($"Function {name} compiled with {lines.Count} expressions.");
    }
}