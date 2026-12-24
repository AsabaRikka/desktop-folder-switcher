using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DesktopFolderSwitcher.Models;

namespace DesktopFolderSwitcher.Storage
{
    public sealed class LayoutStore
    {
        private readonly string _layoutPath;

        public string LayoutPath
        {
            get { return _layoutPath; }
        }

        public LayoutStore(string layoutPath)
        {
            if (string.IsNullOrWhiteSpace(layoutPath))
            {
                throw new ArgumentException("layoutPath cannot be empty.");
            }
            _layoutPath = layoutPath;
        }

        public IconLayoutBook LoadAll()
        {
            if (!File.Exists(_layoutPath))
            {
                return new IconLayoutBook();
            }
            var text = File.ReadAllText(_layoutPath, Encoding.UTF8);
            var book = JsonSerializerHelper.Deserialize<IconLayoutBook>(text);
            if (book == null)
            {
                book = new IconLayoutBook();
            }
            if (book.Entries == null)
            {
                book.Entries = new List<FolderLayoutEntry>();
            }
            return book;
        }

        public List<IconPosition> GetLayout(string folderPath)
        {
            var normalized = ConfigStore.NormalizePath(folderPath);
            if (string.IsNullOrEmpty(normalized))
            {
                return null;
            }
            var book = LoadAll();
            for (int i = 0; i < book.Entries.Count; i++)
            {
                var entry = book.Entries[i];
                if (entry != null &&
                    string.Equals(ConfigStore.NormalizePath(entry.FolderPath), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Icons ?? new List<IconPosition>();
                }
            }
            return null;
        }

        public void SaveLayout(string folderPath, List<IconPosition> icons)
        {
            var normalized = ConfigStore.NormalizePath(folderPath);
            if (string.IsNullOrEmpty(normalized) || icons == null)
            {
                return;
            }
            var book = LoadAll();
            FolderLayoutEntry target = null;
            for (int i = 0; i < book.Entries.Count; i++)
            {
                var entry = book.Entries[i];
                if (entry != null &&
                    string.Equals(ConfigStore.NormalizePath(entry.FolderPath), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    target = entry;
                    break;
                }
            }

            if (target == null)
            {
                target = new FolderLayoutEntry();
                target.FolderPath = normalized;
                book.Entries.Add(target);
            }

            target.UpdatedAtUtc = DateTime.UtcNow.ToString("o");
            target.Icons = new List<IconPosition>(icons);

            var json = JsonSerializerHelper.Serialize(book);
            JsonSerializerHelper.WriteAtomicUtf8(_layoutPath, json);
        }
    }
}
