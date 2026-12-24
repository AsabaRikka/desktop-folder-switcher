using System;
using System.IO;
using System.Text;

namespace DesktopFolderSwitcher.Core
{
    public sealed class AppLogger
    {
        private readonly string _logPath;
        private readonly object _sync = new object();

        public AppLogger(string logPath)
        {
            _logPath = logPath;
        }

        public void Info(string message)
        {
            Write("INFO", message);
        }

        public void Warn(string message)
        {
            Write("WARN", message);
        }

        public void Error(string message, Exception ex)
        {
            string full = ex == null
                ? message
                : string.Format("{0} | {1}: {2}", message, ex.GetType().Name, ex.Message);
            Write("ERROR", full);
        }

        private void Write(string level, string message)
        {
            try
            {
                lock (_sync)
                {
                    string dir = Path.GetDirectoryName(_logPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    string line = string.Format(
                        "[{0}] [{1}] {2}{3}",
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        level,
                        message ?? string.Empty,
                        Environment.NewLine);
                    File.AppendAllText(_logPath, line, new UTF8Encoding(false));
                }
            }
            catch
            {
                // Ignore logging IO failures so core desktop switching is never blocked.
            }
        }
    }
}
