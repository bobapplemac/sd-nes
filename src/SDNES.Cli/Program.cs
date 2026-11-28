using SDNES.Cli;

if (args is ["--help"] or ["-h"])
{
    Console.WriteLine("Usage: SDNES.Cli <script-file|->");
    Console.WriteLine("Run a deterministic headless NES script. Use - to read a script from standard input.");
    return 0;
}

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: SDNES.Cli <script-file|->");
    return 2;
}

try
{
    if (args[0] == "-")
        return ScriptRunner.Run(Console.In, Console.Out, Directory.GetCurrentDirectory());

    string scriptPath = Path.GetFullPath(args[0]);
    using var script = File.OpenText(scriptPath);
    return ScriptRunner.Run(script, Console.Out, Path.GetDirectoryName(scriptPath)!);
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ScriptLineException
    or ArgumentException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
