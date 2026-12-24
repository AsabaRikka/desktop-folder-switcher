using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DesktopFolderSwitcher.Models
{
    [DataContract]
    public sealed class FavoriteFolder
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "path")]
        public string Path { get; set; }

        public FavoriteFolder()
        {
            Name = string.Empty;
            Path = string.Empty;
        }

        public FavoriteFolder(string name, string path)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
        }
    }

    [DataContract]
    public sealed class AppConfig
    {
        [DataMember(Name = "defaultDesktopPath")]
        public string DefaultDesktopPath { get; set; }

        [DataMember(Name = "restoreOnExit")]
        public bool RestoreOnExit { get; set; }

        [DataMember(Name = "saveIconLayouts")]
        public bool SaveIconLayouts { get; set; }

        [DataMember(Name = "hotkey")]
        public string Hotkey { get; set; }

        [DataMember(Name = "favorites")]
        public List<FavoriteFolder> Favorites { get; set; }

        public AppConfig()
        {
            DefaultDesktopPath = string.Empty;
            RestoreOnExit = true;
            SaveIconLayouts = true;
            Hotkey = "Ctrl+Alt+D";
            Favorites = new List<FavoriteFolder>();
        }

        public void EnsureDefaults()
        {
            if (Favorites == null)
            {
                Favorites = new List<FavoriteFolder>();
            }
            if (string.IsNullOrWhiteSpace(Hotkey))
            {
                Hotkey = "Ctrl+Alt+D";
            }
            if (DefaultDesktopPath == null)
            {
                DefaultDesktopPath = string.Empty;
            }
        }
    }
}
