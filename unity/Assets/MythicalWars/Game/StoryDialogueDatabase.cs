using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    [Serializable]
    public sealed class StoryDialogueDatabase
    {
        public const string First = "SC03_D001";
        public const string Last = "SC03_D010";
        public const string Resource = "Story/SC03/Dialogue";
        internal const string HomeFrame = "home";
        internal const string GateFrame = "gate";

        [Serializable]
        public sealed class Line
        {
            public string id, speaker, ru, by, pl, en, next, direction, frameId, voiceId;
            public int order;
            public string[] statuses;

            public string Text => CardLocalization.Text(ru, by, pl, en);
            public string Speaker => speaker == "FATHER"
                ? CardLocalization.Text("Отец", "Бацька", "Ojciec", "Father")
                : CardLocalization.Text("Яромир", "Ярамір", "Jaromir", "Yaromir");
        }

        public Line[] lines;

        public static Dictionary<string, Line> Read(string json)
        {
            var database = JsonUtility.FromJson<StoryDialogueDatabase>(json);
            if (database?.lines == null || database.lines.Length != 10)
                throw new FormatException("SC-03 requires ten dialogue lines.");

            var linesById = new Dictionary<string, Line>(StringComparer.Ordinal);
            foreach (var line in database.lines)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.id)
                    || (line.speaker != "FATHER" && line.speaker != "YAROMIR")
                    || string.IsNullOrWhiteSpace(line.ru) || string.IsNullOrWhiteSpace(line.by)
                    || string.IsNullOrWhiteSpace(line.pl) || string.IsNullOrWhiteSpace(line.en)
                    || line.statuses?.Length != 4 || Array.Exists(line.statuses, string.IsNullOrWhiteSpace)
                    || (!string.IsNullOrEmpty(line.frameId) && line.frameId != HomeFrame && line.frameId != GateFrame)
                    || !linesById.TryAdd(line.id, line))
                    throw new FormatException("Invalid SC-03 dialogue record: " + line?.id);
            }

            var visited = new HashSet<string>();
            var id = First;
            while (!string.IsNullOrWhiteSpace(id))
            {
                if (!linesById.TryGetValue(id, out var line) || !visited.Add(id)
                    || line.order != visited.Count || line.id != $"SC03_D{line.order:D3}"
                    || (string.IsNullOrWhiteSpace(line.next) != (line.id == Last)))
                    throw new FormatException("Invalid SC-03 dialogue link: " + id);
                id = line.next;
            }

            if (visited.Count != linesById.Count)
                throw new FormatException("SC-03 contains unreachable dialogue.");
            return linesById;
        }
    }
}
