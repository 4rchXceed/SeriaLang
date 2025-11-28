using System.Text.RegularExpressions;

public partial class Value
{
    public string type = "Void";
    public string? preProcessedValue = null; // If it's a literal or if the value is a global var (constant), we don't need to wait runtime to get its value
    public string? localVarName = null; // If it's a local var, we store its name here
    public bool isFunctionRawCode = false; // If it's a code block to be executed as a function
    public FunctionInvocationExpression.FunctionInvocationExpressionInfos? functionInvocation = null; // If it's a function invocation, we store its infos here
    public ValueInfos infos = new ValueInfos();
    public class ValueInfos
    {
        public string type { get; set; } = "Void";
        public string? preProcessedValue { get; set; } = null;
        public string? localVarName { get; set; } = null;
        public bool isFunctionRawCode { get; set; } = false;
        public FunctionInvocationExpression.FunctionInvocationExpressionInfos? functionInvocation { get; set; } = null;
    }

    public Value(string? valueRaw, Function? parent = null)
    {
        if (valueRaw is null)
        {
            return; // Used for creating empty instances
        }
        Match codeBlockMatch = CodeBlockRegex().Match(valueRaw);
        if (GlobalVarRegex().IsMatch(valueRaw))
        {
            GlobalReplaceVar? preProcessedValueVar = Typer.globalVars.Find(v => v.name == GlobalVarRegex().Match(valueRaw).Groups[1].Value);
            if (preProcessedValueVar is not null && preProcessedValueVar.value is not null)
            {
                preProcessedValue = preProcessedValueVar.value.preProcessedValue;
                isFunctionRawCode = preProcessedValueVar.value.isFunctionRawCode;
                functionInvocation = preProcessedValueVar.value.functionInvocation;

                type = "GlobalVar";
                GlobalReplaceVar? var = Typer.globalVars.Find(v => v.name == GlobalVarRegex().Match(valueRaw).Groups[1].Value);
                Program.DebugPrint("Looking for global var: " + GlobalVarRegex().Match(valueRaw).Groups[1].Value + " Found: " + (var != null).ToString());
                if (var == null)
                {
                    Typer.CodeError($"- NameError: Global constant '{GlobalVarRegex().Match(valueRaw).Groups[1].Value}' not found", 32);
                }
            }
        }
        else if (LocalVarRegex().IsMatch(valueRaw))
        {
            type = "LocalVar";
            localVarName = LocalVarRegex().Match(valueRaw).Groups[1].Value;
            Program.DebugPrint("Looking for local var: " + localVarName);
        }
        else if (LocalVarWithValue().IsMatch(valueRaw))
        {
            type = "LocalVar";
            string valueAsName = LocalVarWithValue().Match(valueRaw).Groups[1].Value;
            Value? preProcessedValue = new Value(valueAsName);
            if (preProcessedValue is not null && preProcessedValue.infos is not null)
            {
                localVarName = preProcessedValue.infos.preProcessedValue;
                Program.DebugPrint("Looking for local var with global var name: " + localVarName);
            }
            else
            {
                Typer.CodeError($"- NameError: Global constant '{valueAsName}' not found for local var name", 32);
            }
        }
        else if (codeBlockMatch.Success)
        {
            type = "CodeBlock";
            isFunctionRawCode = true;
            FunctionInvocationExpression funcInvoc = new FunctionInvocationExpression(codeBlockMatch.Groups[1].Value, parent);
            functionInvocation = (FunctionInvocationExpression.FunctionInvocationExpressionInfos?)funcInvoc.infos;
            Program.DebugPrint("CodeBlock function invocation: " + valueRaw);
        }
        else if (FunctionInvocationExpression.IsExpression(valueRaw))
        {
            throw new NotImplementedException(); // Not implemented yet, as return is not supported yet
            // type = "FunctionInvocation";
            // FunctionInvocationExpression funcInvoc = new FunctionInvocationExpression(valueRaw);
            // functionInvocation = (FunctionInvocationExpression.FunctionInvocationExpressionInfos?)funcInvoc.infos;
            // Program.DebugPrint("Found function invocation: " + valueRaw);
        }
        else
        {
            bool foundLiteral = false;
            bool concat = false;
            if (valueRaw.StartsWith("&")) // & = concat possibility (only global vars)
            {
                concat = true;
                valueRaw = valueRaw[1..]; // Remove the &
            }
            foreach (KeyValuePair<string, Regex> literal in Literals.literals)
            {
                Match literalMatch = literal.Value.Match(valueRaw);
                if (literalMatch.Success)
                {
                    preProcessedValue = literalMatch.Groups[1].Value;
                    MatchCollection concatMatches = ConcatRegex().Matches(preProcessedValue);
                    if (concat)
                    {
                        foreach (Match concatVal in concatMatches)
                        {
                            string globalVarName = concatVal.Groups[1].Value;
                            GlobalReplaceVar? preProcessedValueVar = Typer.globalVars.Find(v => v.name == globalVarName);
                            if (preProcessedValueVar is not null && preProcessedValueVar.value is not null)
                            {
                                preProcessedValue = preProcessedValue.Replace("${$::" + globalVarName + "}", preProcessedValueVar.value.preProcessedValue ?? ""); // Replace the ${$::var} with its value, or empty string if null
                            }
                            else
                            {
                                Typer.CodeError($"- NameError: Global variable {globalVarName} not found.", 61);
                            }
                        }
                    }
                    type = literal.Key;
                    Program.DebugPrint("Found literal: " + literal.Key + " with value: " + preProcessedValue);
                    foundLiteral = true;
                    break;
                }
            }
            if (!foundLiteral)
            {
                Typer.CodeError($"- TypeError: Value {valueRaw} isn't a known literal/global constant/local variable", 33);
            }
        }
        infos = new ValueInfos
        {
            type = type,
            preProcessedValue = preProcessedValue,
            localVarName = localVarName,
            isFunctionRawCode = isFunctionRawCode,
            functionInvocation = functionInvocation
        };
        Program.DebugPrint($"Value created. Type: {type}, PreProcessedValue: {preProcessedValue}, LocalVarName: {localVarName}");
    }

    [GeneratedRegex("^\\$::([a-zA-Z_]+[a-zA-Z0-9_]*)$")]
    private static partial Regex GlobalVarRegex();

    [GeneratedRegex("^#::([a-zA-Z_]+[a-zA-Z0-9_]*)$")]
    private static partial Regex LocalVarRegex();

    [GeneratedRegex("^#::{(.*)}$")] // Local var where the name is another value
    private static partial Regex LocalVarWithValue();

    [GeneratedRegex("\\${\\$::([a-zA-Z_]+[a-zA-Z0-9_]*)}")]
    private static partial Regex ConcatRegex();

    [GeneratedRegex("^<%(.*)%>$")]
    private static partial Regex CodeBlockRegex();
}