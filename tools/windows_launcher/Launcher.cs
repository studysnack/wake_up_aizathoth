using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Launcher
{
    private const string GameResource = "Payload.wake_up_aizathoth.exe";
    private const string ExtensionResource = "Payload.rigby_godot.dll";

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "MessageBoxW")]
    private static extern int MessageBox(nint handle, string text, string caption, uint type);

    private static int Main(string[] args)
    {
        string? temporaryDirectory = null;
        try
        {
            temporaryDirectory = Path.Combine(Path.GetTempPath(), "wake_up_aizathoth_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporaryDirectory);

            string gamePath = Path.Combine(temporaryDirectory, "wake_up_aizathoth.exe");
            ExtractResource(GameResource, gamePath);
            ExtractResource(ExtensionResource, Path.Combine(temporaryDirectory, "rigby_godot.dll"));

            var start = new ProcessStartInfo(gamePath)
            {
                WorkingDirectory = temporaryDirectory,
                UseShellExecute = false,
            };
            foreach (string argument in args)
                start.ArgumentList.Add(argument);

            using Process process = Process.Start(start) ?? throw new InvalidOperationException("The game process could not be started.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Exception error)
        {
            try
            {
                MessageBox(0, error.Message, "wake up aizathoth", 0x10);
            }
            catch
            {
            }
            return 1;
        }
        finally
        {
            if (temporaryDirectory is not null)
            {
                try
                {
                    Directory.Delete(temporaryDirectory, recursive: true);
                }
                catch
                {
                }
            }
        }
    }

    private static void ExtractResource(string resourceName, string destination)
    {
        using Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Embedded game component is missing: {resourceName}");
        using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        resource.CopyTo(output);
    }
}
