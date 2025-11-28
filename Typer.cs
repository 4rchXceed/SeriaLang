using System.Text.Json;
using System.Text.RegularExpressions;
using Spectre.Console;

public partial class Typer
{
    public static List<Type> expressionTypes = new List<Type>
    {
        typeof(FunctionInvocationExpression),
        typeof(FunctionReturn),
        typeof(IfExpression),
        typeof(ForExpression),
        typeof(LocalVariableExpression),
        typeof(VariableModificationExpression)
    };
    public List<string> lines = new List<string>();
    public static List<GlobalReplaceVar> globalVars = new List<GlobalReplaceVar>();
    public static List<string> variables = new List<string>(); // All variables are GLOBAL, why? It's because MinLang will only support globals
    public static List<Function> functions = new List<Function>();
    public static List<Function> ascodeFunctions = new List<Function>();
    public static List<ImportExpression> imports = new List<ImportExpression>();
    public static List<CustomDefine> customDefines = new List<CustomDefine>();
    public static List<LocalVariableExpression.LocalVariableExpressionInfos> localVariables = new List<LocalVariableExpression.LocalVariableExpressionInfos>(); // This is for simplicity with the compilation with MinLang
    public bool isCompilatorHeaderDefinitionFile = false; // This is a file used to define functions for the compiler, not to be compiled itself
    public static void CodeWarning(string warning, int warningCode = 0)
    {
        if (Program.argsGlobal.Contains("-c+=bypass-warnings"))
        {
            return;
        }
        AnsiConsole.Foreground = ConsoleColor.Yellow;
        AnsiConsole.WriteLine($"[WARNING] {warning} {(warningCode != 0 ? $"(Code {warningCode})" : "")}\n --> {currentContext.lineCode} \n in function {currentContext.function}: {currentContext.file}:{currentContext.Line}");
        AnsiConsole.ResetColors();
    }

    public static void CodeError(string error, int errorCode = 0)
    {
        if (Program.argsGlobal.Contains("-c+=bypass-errors"))
        {
            if (!Program.argsGlobal.Contains("-c+=noerror-ignore-bypass"))
            {
                AnsiConsole.WriteLine("[ERROR BYPASSED] " + error);
            }
            return;
        }
        if (Program.argsGlobal.Contains($"-c+=ignore-{errorCode}"))
        {
            if (!Program.argsGlobal.Contains("-c+=noerror-ignore-bypass"))
            {
                AnsiConsole.WriteLine("[ERROR IGNORED] " + error);
            }
            return;
        }
        if (Program.argsGlobal.Contains("-c+=error-printstack"))
        {
            AnsiConsole.WriteLine(Environment.StackTrace);
        }
        AnsiConsole.Foreground = ConsoleColor.Red;
        AnsiConsole.WriteLine($"[ERROR] {error} {(errorCode != 0 ? $"(Code {errorCode})" : "")}\n --> {currentContext.lineCode} \n in function {currentContext.function}: {currentContext.file}:{currentContext.Line}");
        AnsiConsole.ResetColors();
        Environment.Exit(errorCode != 0 ? errorCode : 1);
    }

    public static void InternalError(string error, int errorCode = 0, bool fatal = false)
    {
        if (Program.argsGlobal.Contains("-c+=error-printstack"))
        {
            AnsiConsole.WriteLine(Environment.StackTrace);
        }
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[INTERNAL ERROR] {error} {(errorCode != 0 ? $"(Code {errorCode})" : "")} **THIS IS NOT SUPPOSED TO HAPPEN, AND IS NOT YOUR FAULT**\n --> {currentContext.lineCode} \n in function {currentContext.function}: {currentContext.file}:{currentContext.Line}");
        Console.ResetColor();
        if (fatal)
        {
            Environment.Exit(errorCode != 0 ? errorCode : 1);
        }
    }

    public static Context currentContext = new Context();

    public void TyperMain(string[] args)
    {
        if (args.Count() < 2)
        {
            Console.WriteLine("Usage: <executable> source output");
            return;
        }
        string source = args[0];
        currentContext.file = source;
        if (!File.Exists(source))
        {
            Console.WriteLine("source needs to exist");
        }
        Program.DebugPrint("Starting compilation of " + source);
        if (source.EndsWith(".uchc"))
        {
            Program.DebugPrint("Detected compiler header definition file.");
            isCompilatorHeaderDefinitionFile = true;
        }
        using StreamReader reader = new(source);
        string code = reader.ReadToEnd();

        string[] linesRaw = code.Split("\n");

        Program.filesWithLines[currentContext.file] = (0, linesRaw.Length);
        foreach (string line in linesRaw)
        {
            lines.Add(line);
        }
        Compile();
    }

    private void Compile()
    {
        AnsiConsole.WriteLine($"[INFO]: Starting compilation of {currentContext.file}...");
        int beforeFunctionsCount = functions.Count;
        int beforeVariablesCount = variables.Count;
        int beforeGlobalVarsCount = globalVars.Count;
        int beforeCustomDefinesCount = customDefines.Count;
        int beforeImportsCount = imports.Count;
        bool hasFirstFunctionBeenFound = false;
        Program.DebugPrint($"File has {lines.Count} lines.");
        for (int currentLine = 0; currentLine < lines.Count; currentLine++)
        {
            string line = lines[currentLine];
            currentContext.Line = currentLine;
            currentContext.lineCode = line;
            string lineTrim = line.Trim();
            bool hasFoundExpression = false;

            // Compilator header definition file
            if (isCompilatorHeaderDefinitionFile)
            {
                if (lineTrim != "" && !lineTrim.StartsWith("//"))
                {
                    lineTrim = lineTrim.Split("//")[0].Trim();
                    lineTrim = lineTrim.Replace("\\/\\/", "//");
                    if (CustomDefine.IsCustomDefineStatement(lineTrim))
                    {
                        Program.DebugPrint("Found custom define at line: " + currentContext.Line);
                        customDefines.Add(new CustomDefine(lineTrim));
                        hasFoundExpression = true;
                    }
                }
                else
                {
                    Program.DebugPrint("Skipping empty line or comment at line: " + currentContext.Line);
                    hasFoundExpression = true;
                }
            }
            // Code file
            else
            {
                // Skip empty lines and comments
                if (lineTrim == "" || lineTrim.StartsWith("//"))
                {
                    Program.DebugPrint("Skipping empty line or comment at line: " + currentContext.Line);
                    continue;
                }
                // Skip inline comments
                lineTrim = lineTrim.Split("//")[0].Trim();
                // Allow escaped comments
                lineTrim = lineTrim.Replace("\\/\\/", "//");

                // ---------: Global vars
                if (!hasFirstFunctionBeenFound)
                {
                    if (GlobalReplaceVar.IsGlobalReplaceVar(lineTrim))
                    {
                        Program.DebugPrint("Found global var at line: " + currentContext.Line);
                        globalVars.Add(new GlobalReplaceVar(lineTrim));
                        continue;
                    }
                }

                // ---------: Imports
                if (!hasFirstFunctionBeenFound)
                {
                    if (ImportExpression.IsImportStatement(lineTrim))
                    {
                        Program.DebugPrint("Found import at line: " + currentContext.Line);
                        ImportExpression importExpression = new ImportExpression(lineTrim);
                        List<string> importParts = [];
                        foreach (ImportExpression import in imports)
                        {
                            importParts.Add(import.filePath);
                        }
                        if (importParts.Contains(importExpression.filePath))
                        {
                            CodeWarning("File already imported: " + importExpression.filePath, 42);
                            continue;
                        }
                        imports.Add(importExpression);
                        continue;
                    }
                }

                // ---------: Functions
                Match regexMatch = FunRegex().Match(lineTrim);
                if (regexMatch.Success)
                {
                    Program.DebugPrint("Found function at line: " + currentContext.Line);
                    // Debug
                    // foreach (Group group in regexMatch.Groups)
                    // {
                    //     Console.WriteLine(group.Value);
                    // }
                    List<string> flags = regexMatch.Groups[1].Value.Split(" ").Select(f => f.Trim().ToLower()).Where(f => f != "").ToList();
                    Program.DebugPrint("Function flags: " + string.Join(", ", flags));
                    bool isAsCode = flags.Contains("ascode");
                    string funName = regexMatch.Groups[2].Value;
                    List<string> alreadyDefinedFunctions = [];
                    foreach (Function fun in functions)
                    {
                        alreadyDefinedFunctions.Add(fun.name);
                    }
                    foreach (CustomDefine def in customDefines)
                    {
                        alreadyDefinedFunctions.Add(def.customDefineFunctionName);
                    }

                    if (alreadyDefinedFunctions.Contains(funName))
                    {
                        CodeError("TypeError: Function " + funName + " already defined", 35);
                    }
                    string argsRaw = regexMatch.Groups[3].Value;
                    List<FunctionArg> args = FunctionArg.ParseFunctionArg(argsRaw);
                    List<string> funBody = new List<string>();
                    bool endOfFunction = false;
                    for (int functionLineIndex = currentLine + 1; functionLineIndex < lines.Count; functionLineIndex++)
                    {
                        if (lines[functionLineIndex].Trim() == funName)
                        {
                            currentLine = functionLineIndex;
                            endOfFunction = true;
                            break;
                        }
                        string funLine = lines[functionLineIndex].Trim();
                        if (funLine == "" || funLine.StartsWith("//"))
                        {
                            continue;
                        }
                        funLine = funLine.Split("//")[0].Trim();
                        funLine = funLine.Replace("\\/\\/", "//");
                        funBody.Add(funLine);
                    }
                    if (!endOfFunction)
                    {
                        currentContext.Line = currentLine + 1;
                        currentContext.lineCode = lines[currentLine + 1];
                        CodeError("Function " + funName + " not closed", 22);
                    }
                    currentContext.function = funName;
                    Function function = new Function(funName, args, isAsCode, flags);
                    hasFoundExpression = true;
                    function.insideCode = funBody;
                    function.lineStart = currentLine - funBody.Count + 1;
                    if (isAsCode)
                    {
                        ascodeFunctions.Add(function);
                    }
                    else
                    {
                        function.Compile(expressionTypes);
                        functions.Add(function);
                    }
                    Program.DebugPrint($"Function {funName} compiled with {args.Count} args and {funBody.Count} lines of code.");
                    hasFirstFunctionBeenFound = true;
                }
            }
            if (!hasFoundExpression)
            {
                CodeError("SyntaxError: Unknown expression", 25);
            }
        }
        AnsiConsole.Foreground = ConsoleColor.Green;
        AnsiConsole.WriteLine($"[OK]: Compilation of {currentContext.file} successful!");
        AnsiConsole.WriteLine($" --> {functions.Count - beforeFunctionsCount} functions, {variables.Count - beforeVariablesCount} variables, {globalVars.Count - beforeGlobalVarsCount} global vars, {customDefines.Count - beforeCustomDefinesCount} custom defines, {imports.Count - beforeImportsCount} imports");
        AnsiConsole.ResetColors();
    }

    public bool Serialize(string filePath)
    {
        Program.DebugPrint("Starting serialization to " + filePath);
        if (!filePath.EndsWith(".ucobject"))
        {
            filePath += ".ucobject";
        }
        try
        {
            UCObject uCObject = new UCObject();
            foreach (GlobalReplaceVar globalVar in globalVars)
            {
                if (globalVar.infos != null)
                {
                    uCObject.globalVars.Add(globalVar.infos);
                }
                else
                {
                    InternalError("Somethings wrong...", 1000, false);
                }
            }
            foreach (CustomDefine customDefine in customDefines)
            {
                if (customDefine.infos != null)
                {
                    uCObject.customDefines.Add(customDefine.infos);
                }
                else
                {
                    InternalError("Somethings wrong...", 1000, false);
                }
            }
            foreach (Function function in functions)
            {
                if (function.infos != null && !function.isAsCode)
                {
                    uCObject.functions.Add(function.infos);
                }
                else
                {
                    InternalError("Somethings wrong...", 1000, false);
                }
            }
            foreach (LocalVariableExpression.LocalVariableExpressionInfos localVar in localVariables)
            {
                if (localVar != null)
                {
                    uCObject.localVariables.Add(localVar);
                }
                else
                {
                    InternalError("Somethings wrong...", 1000, false);
                }
            }
            using (StreamWriter sw = new StreamWriter(filePath))
            {
                Program.DebugPrint("Writing to file...");
                sw.Write(JsonSerializer.Serialize(uCObject, new JsonSerializerOptions { WriteIndented = true }));
            }
            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine("Error writing to file: " + e.Message);
            return false;
        }
    }




    [GeneratedRegex("^(.*)\\s*fun\\s+([A-Za-z0-9_]+)\\(([^\n]*)\\):$")]
    private static partial Regex FunRegex();


}