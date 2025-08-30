#if DEBUG
using System.Diagnostics;
using Verse;

namespace FixesForSBZFridge
{
    public static class Logger
    {
        private static readonly string? logFilePath;

        static Logger()
        {
            try
            {
                string userDataFolder = GenFilePaths.ConfigFolderPath;
                if (!Directory.Exists(userDataFolder))
                    Directory.CreateDirectory(userDataFolder);

                logFilePath = Path.Combine(userDataFolder, "FixesForSBZFridge.log");

                // Start fresh each run
                File.WriteAllText(logFilePath, $"--- Log started at {DateTime.Now} ---{Environment.NewLine}");
            }
            catch
            {
                logFilePath = null;
            }
        }

        public static void Log(string message)
        {
            if (logFilePath == null) return;

            try
            {
                File.AppendAllText(logFilePath, $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        public static void LogCallers(int count = 2, string? message = null)
        {
            try
            {
                var stackTrace = new StackTrace();
                var frames = stackTrace.GetFrames();

                if (frames == null) return;

                // Skip first 2: (0 = LogCallers itself, 1 = the method that called LogCallers)
                int startIndex = 2;
                int endIndex = Math.Min(frames.Length, startIndex + count);

                string callerInfo = "";
                for (int i = startIndex; i < endIndex; i++)
                {
                    var method = frames[i].GetMethod();
                    if (method != null)
                    {
                        callerInfo += $"{method.DeclaringType?.FullName}.{method.Name}";
                        if (i < endIndex - 1)
                            callerInfo += " <- ";
                    }
                }

                Log($"{message ?? "Caller trace"} | {callerInfo}");
            }
            catch
            {
            }
        }
    }
}
#endif