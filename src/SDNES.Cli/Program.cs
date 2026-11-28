using System.Globalization;
using SDNES.Cli;

const string usage = "Usage: SDNES.Cli [--ppu-startup-offset 0|2|4|6] <script-file|->";
if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(usage);
    Console.WriteLine("Run a deterministic headless NES script. Use - to read a script from standard input.");
    Console.WriteLine("The PPU startup offset is measured in master transitions after reset release. The default is 0.");
    return 0;
}

int ppuStartupOffset = 0;
string scriptInput;
if (args is [var scriptArgument] && scriptArgument != "--ppu-startup-offset")
{
    scriptInput = scriptArgument;
}
else if (args is ["--ppu-startup-offset", var offsetArgument, var alignedScriptArgument]
    && int.TryParse(offsetArgument, NumberStyles.None, CultureInfo.InvariantCulture, out ppuStartupOffset)
    && ppuStartupOffset is 0 or 2 or 4 or 6)
{
    scriptInput = alignedScriptArgument;
}
else
{
    Console.Error.WriteLine(usage);
    return 2;
}

try
{
    if (scriptInput == "-")
        return ScriptRunner.Run(Console.In, Console.Out, Directory.GetCurrentDirectory(), ppuStartupOffset);

    string scriptPath = Path.GetFullPath(scriptInput);
    using var script = File.OpenText(scriptPath);
    return ScriptRunner.Run(script, Console.Out, Path.GetDirectoryName(scriptPath)!, ppuStartupOffset);
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ScriptLineException
    or ArgumentException)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
