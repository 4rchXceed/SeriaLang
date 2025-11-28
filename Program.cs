using System.Diagnostics;
using Spectre.Console;

public class Program
{
    public static string[] argsGlobal = [];
    public static Dictionary<string, (int, int)> filesWithLines = new Dictionary<string, (int, int)>();
    public static bool finished = false;
    public static bool verbose = false;

    public static void DebugPrint(string message)
    {
        if (verbose)
        {
            AnsiConsole.Foreground = Color.Salmon1;
            AnsiConsole.WriteLine($"[DEBUG] {message} -> CONTEXT: {Typer.currentContext.file}:{Typer.currentContext.Line}");
            AnsiConsole.ResetColors();
        }
    }

    public static void Main(string[] args)
    {
        argsGlobal = args;
        Typer typer = new Typer();
        if (argsGlobal.Length < 2)
        {
            Console.WriteLine("Usage: <executable> source output [options]");
            return;
        }
        verbose = argsGlobal.Contains("-c+=verbose");
        if (argsGlobal.Contains("-c+=silent"))
        {
            Console.SetOut(TextWriter.Null);
        }
        Task? progressTask = null;
        if (!argsGlobal.Contains("-c+=no-progress"))
        {
            progressTask = Task.Run(() => Progress());
        }
        DateTime compilationStartTime = DateTime.Now;
        typer.TyperMain(argsGlobal);
        AnsiConsole.Foreground = Color.Cyan1;
        AnsiConsole.WriteLine(" --> All files compiled, finalizing (Serialization -> generating .ucobject file (json-format))...");
        if (!argsGlobal.Contains("-c+=no-output"))
        {
            typer.Serialize(argsGlobal[1]);
        }
        finished = true;
        if (progressTask != null)
        {
            progressTask.Wait();
        }
        DateTime compilationEndTime = DateTime.Now;
        double compilationDuration = (compilationEndTime - compilationStartTime).TotalMilliseconds;
        AnsiConsole.Foreground = Color.Magenta1;
        AnsiConsole.WriteLine($" --> Project TOTAL compilation took: {compilationDuration} ms");
        Console.ResetColor();
    }
    public static async Task Progress()
    {
        await AnsiConsole.Progress()
        .AutoClear(false)
        .AutoRefresh(false)
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn(),    // Task description
                new ProgressBarColumn(),        // Progress bar
                new PercentageColumn(),         // Percentage
                new RemainingTimeColumn(),      // Remaining time
                new SpinnerColumn(),            // Spinner
            })
            .Start(ctx =>
            {
                Dictionary<string, (int, ProgressTask)> alreadyCreatedFiles = [];
                while (!finished)
                {
                    foreach (KeyValuePair<string, (int, int)> file in filesWithLines)
                    {
                        if (!alreadyCreatedFiles.TryGetValue(file.Key, out var value))
                        {
                            var task = ctx.AddTask($"[green]Compiling {file.Key}...[/]", maxValue: file.Value.Item2);
                            if (file.Value.Item1 > 0)
                                task.Increment(file.Value.Item1);
                            alreadyCreatedFiles[file.Key] = (file.Value.Item1, task);
                        }
                        else
                        {
                            var (lastLine, task) = value;
                            var delta = file.Value.Item1 - lastLine;
                            if (delta > 0)
                            {
                                task.Increment(delta);
                                alreadyCreatedFiles[file.Key] = (file.Value.Item1, task);
                            }
                        }
                    }
                    ctx.Refresh();
                }

                return Task.CompletedTask;
            });
    }
}