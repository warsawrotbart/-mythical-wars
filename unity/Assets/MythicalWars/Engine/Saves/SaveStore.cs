using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Saves
{
    // Save files under one root folder. Writes go through "<file>.tmp" and a replace, so an interrupted write
    // leaves the previous file whole; an unreadable file is moved aside to "<file>.<UTC time>.bak" and never overwritten.
    // The battle may also be written later: its state is taken at once, the text and the file are made by one background
    // task, a newer request replaces one not started yet; every other battle call waits for that task first.
    public sealed class SaveStore
    {
        private const string SettingsFormat = "mythical-wars-settings";
        private const string DeckFormat = "mythical-wars-deck";
        private const int FormatVersion = 1;
        // Settings got the volume in version 2; version 1 is still read, with the full volume.
        private const int SettingsVersion = 2;
        private const int LegacySettingsVersion = 1;
        private const int FullVolume = 100;
        private const string SettingsFile = "settings.json";
        private const string BattleFile = "battle.json";
        private const string DecksFolder = "decks";
        private const string JsonExtension = ".json";
        private const string UserSource = "user";
        private const string NeutralClass = "Нейтральная";
        private const int MaxNameLength = 60;
        private const int MaxCount = 30;

        private static readonly string[] LegacySettingsFields = { "format", "version", "fast", "reducedMotion" };
        private static readonly string[] SettingsFields = { "format", "version", "fast", "reducedMotion", "volume" };
        private static readonly string[] DeckFields = { "format", "version", "deckId", "name", "classId", "counts" };
        private static readonly Regex DeckIdPattern = new Regex(@"\Auser-[0-9a-f]{32}\z", RegexOptions.CultureInvariant);
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        // Guards the problems, the blocked files and the background write.
        private readonly object _gate = new object();
        private readonly List<SaveProblem> _problems = new List<SaveProblem>();

        // Files that failed with an input/output error: they are not written until the end of the session.
        private readonly HashSet<string> _blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private JObject _pendingBattle;
        private bool _writingBattle;
        private bool _battleWriteFailed;

        public SaveStore(string root)
        {
            Root = root;
        }

        public string Root { get; }

        // A copy: problems may be added while it is read.
        public IReadOnlyList<SaveProblem> Problems
        {
            get
            {
                lock (_gate)
                    return _problems.ToArray();
            }
        }

        // A background write failed and FlushBattle has not told it yet.
        public bool BattleWriteFailed
        {
            get
            {
                lock (_gate)
                    return _battleWriteFailed;
            }
        }

        private string SettingsPath => Path.Combine(Root, SettingsFile);
        private string BattlePath => Path.Combine(Root, BattleFile);
        private string DecksPath => Path.Combine(Root, DecksFolder);

        public SettingsData LoadSettings()
        {
            return Read(SettingsPath, ParseSettings) ?? new SettingsData();
        }

        public bool SaveSettings(SettingsData settings)
        {
            if (settings.Volume < 0 || settings.Volume > FullVolume)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.Volume, $"volume from 0 to {FullVolume} expected");
            if (settings.MusicVolume < 0 || settings.MusicVolume > FullVolume)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.MusicVolume, "Music volume must be between 0 and 100.");
            var root = new JObject
            {
                ["format"] = SettingsFormat,
                ["version"] = SettingsVersion,
                ["fast"] = settings.Fast,
                ["reducedMotion"] = settings.ReducedMotion,
                ["musicEnabled"] = settings.MusicEnabled,
                ["musicVolume"] = settings.MusicVolume,
                ["volume"] = settings.Volume
            };
            if (settings.Cinematic && !settings.Fast)
                root["cinematic"] = true;
            return Write(SettingsPath, SaveJson.Write(root));
        }

        // A finished battle is not continued: its file is deleted.
        public BattleSave LoadBattle(CardData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            WaitForBattle();
            var save = Read(BattlePath, json => BattleSave.Parse(data, json));
            if (save == null || save.Engine.State.Phase != BattlePhase.Ended)
                return save;
            DeleteBattle();
            return null;
        }

        public bool SaveBattle(BattleSave save)
        {
            if (save == null)
                throw new ArgumentNullException(nameof(save));
            WaitForBattle();
            return Write(BattlePath, save.ToJson());
        }

        // The state is taken now on the calling thread; the text and the file are made in the background.
        public void SaveBattleLater(BattleSave save)
        {
            if (save == null)
                throw new ArgumentNullException(nameof(save));
            var root = save.ToJObject();
            lock (_gate)
            {
                _pendingBattle = root;
                if (_writingBattle)
                    return;
                _writingBattle = true;
            }
            Task.Run(WriteBattles);
        }

        // Waits for the background write; false if any write failed since the previous call.
        public bool FlushBattle()
        {
            WaitForBattle();
            lock (_gate)
            {
                var failed = _battleWriteFailed;
                _battleWriteFailed = false;
                return !failed;
            }
        }

        // A file that could not be read stays where it is until the end of the session. A failed delete leaves the
        // file as it is: a caller that ends a battle writes the finished state first, so a next load deletes it again.
        public void DeleteBattle()
        {
            WaitForBattle();
            if (IsBlocked(BattlePath))
                return;
            try
            {
                File.Delete(BattlePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The file stays; see above.
            }
        }

        public IReadOnlyList<DeckDefinition> LoadDecks()
        {
            string[] files;
            try
            {
                if (!Directory.Exists(DecksPath))
                    return Array.Empty<DeckDefinition>();
                files = Directory.GetFiles(DecksPath, "*" + JsonExtension);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AddProblem(new SaveProblem(DecksPath, null, e.Message));
                return Array.Empty<DeckDefinition>();
            }
            var decks = new List<DeckDefinition>();
            foreach (var file in files.Where(file => file.EndsWith(JsonExtension, StringComparison.Ordinal))
                         .OrderBy(file => Path.GetFileNameWithoutExtension(file), StringComparer.Ordinal))
            {
                var deckId = Path.GetFileNameWithoutExtension(file);
                var deck = Read(file, json => ParseDeck(json, deckId));
                if (deck != null)
                    decks.Add(deck);
            }
            return decks.AsReadOnly();
        }

        // Invalid arguments throw ArgumentException; a failed write returns null and the previous file stays whole.
        public DeckDefinition SaveDeck(string deckId, string name, string classId, IReadOnlyList<DeckEntry> cards)
        {
            CheckDeckId(deckId, nameof(deckId));
            if (name == null || name.Trim().Length == 0 || name.Length > MaxNameLength)
                throw new ArgumentException($"non-empty name of at most {MaxNameLength} characters expected", nameof(name));
            if (classId == null || classId == NeutralClass || !CardVocabulary.Classes.TryGetValue(classId, out var deckClass))
                throw new ArgumentException($"unknown deck class \"{classId}\"", nameof(classId));
            if (cards == null)
                throw new ArgumentNullException(nameof(cards));
            var counts = new JObject();
            foreach (var entry in cards)
            {
                if (string.IsNullOrEmpty(entry.CardId) || counts[entry.CardId] != null)
                    throw new ArgumentException($"empty or repeated card ID \"{entry.CardId}\"", nameof(cards));
                if (entry.Count < 1 || entry.Count > MaxCount)
                    throw new ArgumentException($"count from 1 to {MaxCount} expected for \"{entry.CardId}\", found {entry.Count}",
                        nameof(cards));
                counts[entry.CardId] = entry.Count;
            }
            var root = new JObject
            {
                ["format"] = DeckFormat,
                ["version"] = FormatVersion,
                ["deckId"] = deckId,
                ["name"] = name,
                ["classId"] = classId,
                ["counts"] = counts
            };
            if (!Write(DeckPath(deckId), SaveJson.Write(root)))
                return null;
            return new DeckDefinition(deckId, name, classId, deckClass, UserSource, cards.ToList().AsReadOnly());
        }

        public bool DeleteDeck(string deckId)
        {
            CheckDeckId(deckId, nameof(deckId));
            var path = DeckPath(deckId);
            // A file that could not be read stays where it is until the end of the session.
            if (IsBlocked(path))
                return false;
            try
            {
                if (!File.Exists(path))
                    return false;
                File.Delete(path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static string NewDeckId()
        {
            return UserSource + "-" + Guid.NewGuid().ToString("N");
        }

        private string DeckPath(string deckId)
        {
            return Path.Combine(DecksPath, deckId + JsonExtension);
        }

        private static void CheckDeckId(string deckId, string argument)
        {
            if (deckId == null || !DeckIdPattern.IsMatch(deckId))
                throw new ArgumentException($"deck ID like \"user-<32 hex digits>\" expected, found \"{deckId}\"", argument);
        }

        private static SettingsData ParseSettings(string json)
        {
            var root = SaveJson.Load(json);
            // The header first: the fields depend on the version.
            var legacy = root["version"] is JValue { Value: long number } && number == LegacySettingsVersion;
            SaveJson.CheckHeader(root, SettingsFormat, legacy ? LegacySettingsVersion : SettingsVersion);
            var fields = legacy ? LegacySettingsFields : SettingsFields;
            if (!legacy && root["cinematic"] != null)
                fields = fields.Append("cinematic").ToArray();
            if (!legacy && root["musicEnabled"] != null)
                fields = fields.Append("musicEnabled").ToArray();
            if (!legacy && root["musicVolume"] != null)
                fields = fields.Append("musicVolume").ToArray();
            SaveJson.CheckFields(root, "", fields);
            return new SettingsData
            {
                Fast = SaveJson.Flag(root, "", "fast"),
                Cinematic = root["cinematic"] != null && SaveJson.Flag(root, "", "cinematic"),
                ReducedMotion = SaveJson.Flag(root, "", "reducedMotion"),
                MusicEnabled = root["musicEnabled"] == null || SaveJson.Flag(root, "", "musicEnabled"),
                MusicVolume = root["musicVolume"] == null ? 65 : SaveJson.Number(root, "", "musicVolume", 0, FullVolume),
                Volume = legacy ? FullVolume : SaveJson.Number(root, "", "volume", 0, FullVolume)
            };
        }

        private static DeckDefinition ParseDeck(string json, string fileDeckId)
        {
            var root = SaveJson.Load(json);
            SaveJson.CheckFields(root, "", DeckFields);
            SaveJson.CheckHeader(root, DeckFormat, FormatVersion);
            var deckId = SaveJson.Text(root, "", "deckId");
            if (!DeckIdPattern.IsMatch(deckId) || deckId != fileDeckId)
                throw SaveJson.Error("deckId", $"\"{fileDeckId}\" (the file name) expected, found \"{deckId}\"");
            var name = SaveJson.Text(root, "", "name");
            if (name.Trim().Length == 0 || name.Length > MaxNameLength)
                throw SaveJson.Error("name", $"non-empty string of at most {MaxNameLength} characters expected, found \"{name}\"");
            var classId = SaveJson.Text(root, "", "classId");
            if (classId == NeutralClass || !CardVocabulary.Classes.TryGetValue(classId, out var deckClass))
                throw SaveJson.Error("classId", $"unknown deck class \"{classId}\"");
            var counts = SaveJson.Object(root, "", "counts");
            var entries = new List<DeckEntry>();
            foreach (var property in counts.Properties())
            {
                if (property.Name.Length == 0)
                    throw SaveJson.Error("counts", "empty card ID");
                entries.Add(new DeckEntry(property.Name, SaveJson.Number(counts, "counts", property.Name, 1, MaxCount)));
            }
            return new DeckDefinition(deckId, name, classId, deckClass, UserSource, entries.AsReadOnly());
        }

        // Missing file → null. Unreadable content → the file is moved aside, null. Input/output error → the file
        // stays and is not written again this session, null.
        private T Read<T>(string path, Func<string, T> parse) where T : class
        {
            string json;
            try
            {
                if (!File.Exists(path))
                    return null;
                json = File.ReadAllText(path, Utf8);
            }
            catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException)
            {
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Block(path, e.Message);
                return null;
            }
            try
            {
                return parse(json);
            }
            catch (SaveDataException e)
            {
                MoveAside(path, e.Message);
                return null;
            }
        }

        private void MoveAside(string path, string message)
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            try
            {
                var target = $"{path}.{stamp}.bak";
                for (var number = 2; File.Exists(target); number++)
                    target = $"{path}.{stamp}-{number}.bak";
                File.Move(path, target);
                AddProblem(new SaveProblem(path, target, message));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Block(path, $"{message}; {e.Message}");
            }
        }

        private void Block(string path, string message)
        {
            lock (_gate)
            {
                _blocked.Add(path);
                _problems.Add(new SaveProblem(path, null, message));
            }
        }

        private void AddProblem(SaveProblem problem)
        {
            lock (_gate)
                _problems.Add(problem);
        }

        private bool IsBlocked(string path)
        {
            lock (_gate)
                return _blocked.Contains(path);
        }

        // The background task: writes the newest state until none is left.
        private void WriteBattles()
        {
            while (true)
            {
                JObject root;
                lock (_gate)
                {
                    root = _pendingBattle;
                    _pendingBattle = null;
                    if (root == null)
                    {
                        _writingBattle = false;
                        Monitor.PulseAll(_gate);
                        return;
                    }
                }
                bool written;
                try
                {
                    written = Write(BattlePath, SaveJson.Write(root));
                }
                catch (Exception)
                {
                    // Nothing may stop the task: the waiting calls would hang.
                    written = false;
                }
                if (!written)
                {
                    lock (_gate)
                        _battleWriteFailed = true;
                }
            }
        }

        private void WaitForBattle()
        {
            lock (_gate)
            {
                while (_writingBattle)
                    Monitor.Wait(_gate);
            }
        }

        private bool Write(string path, string text)
        {
            if (IsBlocked(path))
                return false;
            var temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = Utf8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    // The temporary file is overwritten by the next write and never read.
                }
                return false;
            }
        }
    }
}
