using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Launcher
{
    private const string GameResource = "Payload.wake_up_aizathoth.exe";
    private const string ExtensionResource = "Payload.rigby_godot.dll";
    // 디버그 빌드(ConsoleLauncher=true)에만 있다. Godot 콘솔 래퍼가 옆의 게임 exe를 실행하고 로그를 이 터미널로 넘긴다.
    private const string ConsoleResource = "Payload.wake_up_aizathoth.console.exe";

    [DllImport("kernel32.dll")]
    private static extern uint GetConsoleProcessList(uint[] processList, uint count);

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
            bool console = HasResource(ConsoleResource);
            if (console)
            {
                string consolePath = Path.Combine(temporaryDirectory, "wake_up_aizathoth.console.exe");
                ExtractResource(ConsoleResource, consolePath);
                gamePath = consolePath;
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine("wake up aizathoth (debug) — 게임 로그가 이 창에 나옵니다. 퍼즐 정답은 PUZZLE_ANSWER 줄을 보세요.");
            }

            var start = new ProcessStartInfo(gamePath)
            {
                WorkingDirectory = temporaryDirectory,
                UseShellExecute = false,
            };
            foreach (string argument in args)
                start.ArgumentList.Add(argument);

            using Process process = Process.Start(start) ?? throw new InvalidOperationException("The game process could not be started.");
            process.WaitForExit();
            if (console && OwnsConsoleWindow())
            {
                // 더블클릭으로 열린 창이면 바로 닫히지 않게 기다린다(이미 열린 터미널에서 실행했으면 그냥 끝낸다).
                Console.WriteLine();
                Console.WriteLine($"게임이 종료되었습니다(종료 코드 {process.ExitCode}). Enter를 누르면 창을 닫습니다.");
                Console.ReadLine();
            }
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

    private static bool HasResource(string resourceName) =>
        Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains(resourceName);

    private static bool OwnsConsoleWindow()
    {
        try
        {
            return !Console.IsInputRedirected && GetConsoleProcessList(new uint[4], 4) <= 1;
        }
        catch
        {
            return false;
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
