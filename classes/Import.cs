using System.Text.RegularExpressions;

public partial class ImportExpression
{
    public string filePath = "";
    public static bool IsImportStatement(string line)
    {
        return ImportRegex().IsMatch(line);
    }

    public static List<string> GetFolderToSearch()
    {
        List<string> folders = new List<string>();
        foreach (string arg in Program.argsGlobal)
        {
            if (arg.StartsWith("-I"))
            {
                string folder = arg[2..];
                if (Directory.Exists(folder))
                {
                    folders.Add(folder);
                }
                else
                {
                    if (File.Exists("config.lib.env"))
                    {
                        // Allow libs to be specified in config.lib.env (e.g., MCLIB=path/to/lib)
                        string[] configLines = File.ReadAllLines("config.lib.env");
                        foreach (string line in configLines)
                        {
                            string libName = line.Split('=')[0].Trim();
                            string libPath = line.Split('=')[1].Trim();
                            if (libName.Equals(folder, StringComparison.CurrentCultureIgnoreCase) && Directory.Exists(libPath))
                            {
                                folders.Add(libPath);
                            }
                            else if (libName.Equals(folder, StringComparison.CurrentCultureIgnoreCase) && !Directory.Exists(libPath))
                            {
                                Typer.CodeError($"ImportError: Import folder '{libPath}' does not exist", 43);
                            }
                        }
                    }
                }
            }
        }
        return folders;
    }

    public ImportExpression(string line)
    {
        Match match = ImportRegex().Match(line);
        if (!match.Success)
        {
            Typer.CodeError("Invalid import statement", 1001);
        }
        filePath = match.Groups[1].Value;
        if (!File.Exists(filePath))
        {
            List<string> foldersToSearch = GetFolderToSearch();
            bool found = false;
            foreach (string folder in foldersToSearch)
            {
                string combinedPath = Path.Combine(folder, filePath);
                if (File.Exists(combinedPath))
                {
                    filePath = combinedPath;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                Typer.CodeError($"ImportError: Import file '{filePath}' does not exist", 41);
            }
        }
        string fullLibPath = Path.GetFullPath(filePath);
        foreach (ImportExpression path in Typer.imports)
        {
            string otherImportFullPath = Path.GetFullPath(path.filePath);
            if (fullLibPath.Equals(otherImportFullPath, StringComparison.CurrentCultureIgnoreCase))
            {
                Typer.CodeWarning($"Warning: Import path '{fullLibPath}' is already imported as '{path.filePath}'", 42);
                return;
            }
        }
        string lastFilePath = Typer.currentContext.file;
        Program.DebugPrint($"Importing file: {filePath}");
        Typer fileTyper = new Typer();
        fileTyper.TyperMain([filePath, "N/A"]);
        Typer.currentContext.file = lastFilePath;
        Program.DebugPrint($"Finished importing file: {filePath}");
    }

    [GeneratedRegex("^\\%import\\s+([^\\s]+[\\.ucl|\\.uchc])$")]
    public static partial Regex ImportRegex();
}