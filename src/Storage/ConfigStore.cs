using System;
using System.IO;
using System.Text;
using DesktopFolderSwitcher.Models;

namespace DesktopFolderSwitcher.Storage
{
    public sealed class ConfigStore
    {
        private readonly string _configPath;

        public string ConfigPath
        {
            get { return _configPath; }
        }

        public ConfigStore(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath))
            {
                throw new ArgumentException("configPath cannot be empty.");
            }
            _configPath = configPath;
        }

        public AppConfig Load(string fallbackDefaultDesktopPath)
        {
            AppConfig config = null;
            if (File.Exists(_configPath))
            {
                var text = File.ReadAllText(_configPath, Encoding.UTF8);
                config = JsonSerializerHelper.Deserialize<AppConfig>(text);
            }

            bool dirty = false;
            if (config == null)
            {
                config = new AppConfig();
                dirty = true;
            }

            config.EnsureDefaults();

            if (string.IsNullOrWhiteSpace(config.DefaultDesktopPath) &&
                !string.IsNullOrWhiteSpace(fallbackDefaultDesktopPath))
            {
                config.DefaultDesktopPath = NormalizePath(fallbackDefaultDesktopPath);
                dirty = true;
            }

            if (dirty)
            {
                Save(config);
            }

            return config;
        }

        public void Save(AppConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }
            config.EnsureDefaults();
            var json = JsonSerializerHelper.Serialize(config);
            JsonSerializerHelper.WriteAtomicUtf8(_configPath, json);
        }

        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }
            var full = Path.GetFullPath(path.Trim());
            var root = Path.GetPathRoot(full);
            if (!string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
            {
                full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            return full;
        }
    }
}
