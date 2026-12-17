using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MythicalWars.Game;
using UnityEditor;
using UnityEngine;

internal static class StoryDialogueImporter
{
    private const string Output = "Assets/MythicalWars/Resources/Story/SC03/Dialogue.json";

    [MenuItem("Mythical Wars/Story/Import SC-03 CSV")]
    private static void Import()
    {
        var input = EditorUtility.OpenFilePanel("Import SC-03 dialogue", "", "csv");
        if (string.IsNullOrEmpty(input))
            return;

        try
        {
            var rows = ReadCsv(File.ReadAllText(input));
            if (rows.Count == 0)
                throw new FormatException("The SC-03 export is empty.");

            var headers = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rows[0].Count; i++)
                headers.Add(rows[0][i].Trim(), i);
            var lines = new List<StoryDialogueDatabase.Line>();
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string Cell(string field)
                {
                    if (!headers.TryGetValue(field, out int index))
                        throw new FormatException("Missing CSV column: " + field);
                    return index < row.Count ? row[index] : "";
                }

                var id = Cell("ID реплики").Trim();
                if (id.Length == 0)
                {
                    if (row.Exists(value => !string.IsNullOrWhiteSpace(value)))
                        throw new FormatException("Missing dialogue ID at CSV row " + (i + 1));
                    continue;
                }

                if (!int.TryParse(Cell("Порядок"), out int order))
                    throw new FormatException("Invalid dialogue order for " + id);

                lines.Add(new StoryDialogueDatabase.Line
                {
                    id = id, order = order, speaker = Cell("Speaker_ID").Trim(),
                    ru = Cell("RU"), by = Cell("BY"), pl = Cell("PL"), en = Cell("EN"),
                    statuses = new[] { Cell("RU статус"), Cell("BY статус"), Cell("PL статус"), Cell("EN статус") },
                    next = Cell("Следующая реплика").Trim(), direction = Cell("Режиссура"),
                    frameId = Cell("Frame_ID").Trim(), voiceId = Cell("Voice_ID").Trim()
                });
            }

            var json = JsonUtility.ToJson(new StoryDialogueDatabase { lines = lines.ToArray() }, true);
            StoryDialogueDatabase.Read(json);
            var pending = lines.FindAll(line => Array.Exists(line.statuses, status => status.Trim() != "Утверждено"));
            var temp = Path.Combine("Temp", Path.GetRandomFileName());
            try
            {
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (File.Exists(Output))
                    File.Replace(temp, Output, null);
                else
                    File.Move(temp, Output);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }

            AssetDatabase.ImportAsset(Output);
            Debug.Log($"SC-03: imported {lines.Count} lines.");
            if (pending.Count > 0)
                Debug.LogWarning("SC-03: translations awaiting approval in " + string.Join(", ", pending.ConvertAll(line => line.id)));
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("SC-03", error.Message, "OK");
        }
    }

    private static List<List<string>> ReadCsv(string csv)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (c == '"')
            {
                if (quoted && i + 1 < csv.Length && csv[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (!quoted && (c == ',' || c == '\r' || c == '\n'))
            {
                row.Add(cell.ToString());
                cell.Clear();
                if (c == ',')
                    continue;
                if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                    i++;
                rows.Add(row);
                row = new List<string>();
            }
            else
            {
                cell.Append(c);
            }
        }

        if (quoted)
            throw new FormatException("Unclosed quotation in the CSV export.");
        if (row.Count > 0 || cell.Length > 0)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
