using System.Diagnostics;

namespace GameLauncher;

internal static class GameProcessDetector
{
    public static bool IsRunning(string processName)
    {
        foreach (var process in Process.GetProcessesByName(processName))
        {
            using (process)
            {
                try
                {
                    if (!process.HasExited)
                        return true;
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        return false;
    }
}