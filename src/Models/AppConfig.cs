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
    public sealed class VirtualDesktopBinding
    {
        [DataMember(Name = "desktopId")]
        public string DesktopId { get; set; }

        [DataMember(Name = "folderPath")]
        public string FolderPath { get; set; }

        public VirtualDesktopBinding()
        {
            DesktopId = string.Empty;
            FolderPath = string.Empty;
        }

        public VirtualDesktopBinding(string desktopId, string folderPath)
        {
            DesktopId = desktopId ?? string.Empty;
            FolderPath = folderPath ?? string.Empty;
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

        [DataMember(Name = "enableVirtualDesktopSync")]
        public bool EnableVirtualDesktopSync { get; set; }

        [DataMember(Name = "hotkey")]
        public string Hotkey { get; set; }

        [DataMember(Name = "favorites")]
        public List<FavoriteFolder> Favorites { get; set; }

        [DataMember(Name = "virtualDesktopBindings")]
        public List<VirtualDesktopBinding> VirtualDesktopBindings { get; set; }

        public AppConfig()
        {
            InitDefaults();
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            InitDefaults();
        }

        private void InitDefaults()
        {
            DefaultDesktopPath = string.Empty;
            RestoreOnExit = true;
            SaveIconLayouts = true;
            EnableVirtualDesktopSync = true;
            Hotkey = "Ctrl+Alt+D";
            Favorites = new List<FavoriteFolder>();
            VirtualDesktopBindings = new List<VirtualDesktopBinding>();
        }

        public void EnsureDefaults()
        {
            if (Favorites == null)
            {
                Favorites = new List<FavoriteFolder>();
            }
            if (VirtualDesktopBindings == null)
            {
                VirtualDesktopBindings = new List<VirtualDesktopBinding>();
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
