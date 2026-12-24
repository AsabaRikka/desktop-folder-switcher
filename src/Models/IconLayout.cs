using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DesktopFolderSwitcher.Models
{
    [DataContract]
    public sealed class IconPosition
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "x")]
        public int X { get; set; }

        [DataMember(Name = "y")]
        public int Y { get; set; }

        public IconPosition()
        {
            Name = string.Empty;
        }

        public IconPosition(string name, int x, int y)
        {
            Name = name ?? string.Empty;
            X = x;
            Y = y;
        }
    }

    [DataContract]
    public sealed class FolderLayoutEntry
    {
        [DataMember(Name = "folderPath")]
        public string FolderPath { get; set; }

        [DataMember(Name = "updatedAtUtc")]
        public string UpdatedAtUtc { get; set; }

        [DataMember(Name = "icons")]
        public List<IconPosition> Icons { get; set; }

        public FolderLayoutEntry()
        {
            FolderPath = string.Empty;
            UpdatedAtUtc = string.Empty;
            Icons = new List<IconPosition>();
        }
    }

    [DataContract]
    public sealed class IconLayoutBook
    {
        [DataMember(Name = "entries")]
        public List<FolderLayoutEntry> Entries { get; set; }

        public IconLayoutBook()
        {
            Entries = new List<FolderLayoutEntry>();
        }
    }
}
