using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MythicalWars.Game
{
    internal sealed class HamletRouteProgress
    {
        private const string SaveKey = "MW.Story3D.Progress.v1";
        private const string PositionKey = "MW.Story3D.Checkpoint.v1";
        private readonly bool persist;
        private readonly HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
        internal string Checkpoint { get; private set; }

        internal HamletRouteProgress(bool persist, bool resume)
        {
            this.persist = persist;
            if (!persist || !resume) return;
            foreach (var id in PlayerPrefs.GetString(SaveKey, "").Split(','))
                if (!string.IsNullOrEmpty(id)) done.Add(id);
            Checkpoint = PlayerPrefs.GetString(PositionKey, "");
        }

        internal static bool HasSave => PlayerPrefs.HasKey(SaveKey);
        internal static void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(PositionKey);
            PlayerPrefs.Save();
        }

        internal bool Has(string id) => done.Contains(id);
        internal bool Allows(string requirements) => string.IsNullOrEmpty(requirements) ||
            requirements.Split(',').All(done.Contains);

        internal void Complete(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            done.Add(id);
            Checkpoint = id;
            Save();
        }

        internal void Save()
        {
            if (!persist) return;
            PlayerPrefs.SetString(SaveKey, string.Join(",", done.OrderBy(x => x)));
            PlayerPrefs.SetString(PositionKey, Checkpoint ?? "");
            PlayerPrefs.Save();
        }
    }
}
