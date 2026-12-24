using System;
using System.Collections.Generic;
using System.Threading;
using DesktopFolderSwitcher.Models;

namespace DesktopFolderSwitcher.Core
{
    public static class LayoutRestoreHelper
    {
        public static int RestoreReliably(
            IDesktopPlatform platform,
            List<IconPosition> targetLayout,
            int maxWaitMs,
            Func<bool> isCancelled)
        {
            if (targetLayout == null || targetLayout.Count == 0)
            {
                return 0;
            }
            if (maxWaitMs <= 0)
            {
                return platform.RestoreIcons(targetLayout);
            }

            var expectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < targetLayout.Count; i++)
            {
                if (!string.IsNullOrEmpty(targetLayout[i].Name))
                {
                    expectedNames.Add(targetLayout[i].Name);
                }
            }

            int targetThreshold = Math.Min(expectedNames.Count, Math.Max(1, expectedNames.Count - 1));
            int waited = 0;
            int step = 50;
            int budget = Math.Max(maxWaitMs, 1200);

            while (waited < budget)
            {
                if (isCancelled != null && isCancelled())
                {
                    return 0;
                }
                Thread.Sleep(step);
                waited += step;

                var live = platform.CaptureIcons();
                if (CountMatchedNames(live, expectedNames) >= targetThreshold)
                {
                    break;
                }
                if (waited >= 400)
                {
                    step = 100;
                }
            }

            if (isCancelled != null && isCancelled())
            {
                return 0;
            }

            int restored = platform.RestoreIcons(targetLayout);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                Thread.Sleep(240);
                if (isCancelled != null && isCancelled())
                {
                    return restored;
                }
                var after = platform.CaptureIcons();
                if (!HasPositionDrift(after, targetLayout, 4))
                {
                    break;
                }
                restored = platform.RestoreIcons(targetLayout);
            }

            return restored;
        }

        private static int CountMatchedNames(List<IconPosition> icons, HashSet<string> expectedNames)
        {
            if (icons == null || icons.Count == 0)
            {
                return 0;
            }
            int matched = 0;
            for (int i = 0; i < icons.Count; i++)
            {
                if (expectedNames.Contains(icons[i].Name))
                {
                    matched++;
                }
            }
            return matched;
        }

        private static bool HasPositionDrift(List<IconPosition> actual, List<IconPosition> expected, int tolerancePx)
        {
            if (actual == null || actual.Count == 0)
            {
                return false;
            }
            var map = new Dictionary<string, IconPosition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < expected.Count; i++)
            {
                if (!string.IsNullOrEmpty(expected[i].Name) && !map.ContainsKey(expected[i].Name))
                {
                    map[expected[i].Name] = expected[i];
                }
            }
            for (int i = 0; i < actual.Count; i++)
            {
                IconPosition target;
                if (map.TryGetValue(actual[i].Name, out target))
                {
                    if (Math.Abs(actual[i].X - target.X) > tolerancePx ||
                        Math.Abs(actual[i].Y - target.Y) > tolerancePx)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
