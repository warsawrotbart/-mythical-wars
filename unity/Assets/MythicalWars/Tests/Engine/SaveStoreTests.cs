using System;
using System.IO;
using System.Linq;
using System.Text;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    // Every test works in its own folder under the system temporary path; the player's data folder is never touched.
    public sealed class SaveStoreTests
    {
        private const string Settings =
            "{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true,\"reducedMotion\":false}";

        private const string SettingsWithVolume =
            "{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":false,\"reducedMotion\":true,\"volume\":70}";

        private const string DeckA = "user-00000000000000000000000000000001";
        private const string DeckB = "user-00000000000000000000000000000002";
        private const string DeckC = "user-00000000000000000000000000000003";

        private CardData _data;
        private string _root;
        private SaveStore _store;

        private string SettingsPath => Path.Combine(_root, "settings.json");
        private string BattlePath => Path.Combine(_root, "battle.json");
        private string DecksPath => Path.Combine(_root, "decks");

        [OneTimeSetUp]
        public void LoadCards()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
        }

        [SetUp]
        public void CreateFolder()
        {
            _root = Path.Combine(Path.GetTempPath(), "mw-save-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _store = new SaveStore(_root);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [Test]
        public void CinematicSettingsRoundTrip()
        {
            Assert.That(_store.SaveSettings(new SettingsData { Cinematic = true }));
            var restored = new SaveStore(_root).LoadSettings();
            Assert.That(restored.Cinematic && !restored.Fast);
        }

        [Test]
        public void MissingSettingsGiveDefaultsWithoutAFile()
        {
            var settings = _store.LoadSettings();

            Assert.That(settings.Fast, Is.False);
            Assert.That(settings.ReducedMotion, Is.False);
            Assert.That(settings.Volume, Is.EqualTo(100));
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
            Assert.That(_store.Problems, Is.Empty);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void SettingsAreReadBack(bool fast, bool reducedMotion)
        {
            Assert.That(_store.SaveSettings(new SettingsData { Fast = fast, ReducedMotion = reducedMotion }), Is.True);

            var settings = new SaveStore(_root).LoadSettings();
            Assert.That(settings.Fast, Is.EqualTo(fast));
            Assert.That(settings.ReducedMotion, Is.EqualTo(reducedMotion));
            Assert.That(settings.MusicEnabled, Is.True);
            Assert.That(settings.MusicVolume, Is.EqualTo(65));
            var bytes = File.ReadAllBytes(SettingsPath);
            Assert.That(bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "UTF-8 without BOM");
            Assert.That(Encoding.UTF8.GetString(bytes), Is.EqualTo(
                $"{{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":{Lower(fast)},\"reducedMotion\":{Lower(reducedMotion)},\"musicEnabled\":true,\"musicVolume\":65,\"volume\":100}}"));
        }

        [TestCase(0)]
        [TestCase(40)]
        [TestCase(100)]
        public void VolumeIsReadBack(int volume)
        {
            Assert.That(_store.SaveSettings(new SettingsData { Fast = true, Volume = volume }), Is.True);

            var settings = new SaveStore(_root).LoadSettings();
            Assert.That(settings.Volume, Is.EqualTo(volume));
            Assert.That(settings.Fast, Is.True);
            Assert.That(File.ReadAllText(SettingsPath), Does.Contain("\"version\":2").And.EndWith($",\"volume\":{volume}}}"));
        }

        [TestCase(101)]
        [TestCase(-1)]
        public void VolumeOutOfRangeIsNotWritten(int volume)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _store.SaveSettings(new SettingsData { Volume = volume }));
            Assert.That(File.Exists(SettingsPath), Is.False);
        }

        // Settings written before the volume: read as they are, with the full volume; the file stays untouched.
        [Test]
        public void SettingsWithoutVolumeKeepThePaceAndTheMotion()
        {
            File.WriteAllText(SettingsPath,
                "{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true,\"reducedMotion\":true}");
            var before = File.ReadAllBytes(SettingsPath);

            var settings = _store.LoadSettings();

            Assert.That(settings.Fast, Is.True);
            Assert.That(settings.ReducedMotion, Is.True);
            Assert.That(settings.Volume, Is.EqualTo(100));
            Assert.That(_store.Problems, Is.Empty);
            Assert.That(File.ReadAllBytes(SettingsPath), Is.EqualTo(before));
            Assert.That(Directory.GetFiles(_root), Is.EqualTo(new[] { SettingsPath }));
        }

        [Test]
        public void TheSampleSettingsWithVolumeAreValid()
        {
            File.WriteAllText(SettingsPath, SettingsWithVolume);

            var settings = _store.LoadSettings();
            Assert.That(settings.ReducedMotion, Is.True);
            Assert.That(settings.Volume, Is.EqualTo(70));
            Assert.That(_store.Problems, Is.Empty);
        }

        [Test]
        public void TheSampleSettingsAreValid()
        {
            File.WriteAllText(SettingsPath, Settings);

            Assert.That(_store.LoadSettings().Fast, Is.True);
            Assert.That(_store.Problems, Is.Empty);
        }

        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true", "")]
        [TestCase("not json", "")]
        [TestCase("[]", "")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"fast\":true,\"reducedMotion\":false}", "format: ")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":3,\"fast\":true,\"reducedMotion\":false,\"volume\":70}", "version: ")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":true,\"reducedMotion\":false}", "volume: field is missing")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true,\"reducedMotion\":false,\"volume\":70}", "volume: unknown field")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":true,\"reducedMotion\":false,\"volume\":101}", "volume: integer")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":true,\"reducedMotion\":false,\"volume\":-1}", "volume: integer")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":true,\"reducedMotion\":false,\"volume\":1.5}", "volume: integer")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":2,\"fast\":true,\"reducedMotion\":false,\"volume\":\"70\"}", "volume: integer")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true,\"reducedMotion\":false,\"x\":1}", "x: unknown field")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":true}", "reducedMotion: field is missing")]
        [TestCase("{\"format\":\"mythical-wars-settings\",\"version\":1,\"fast\":1,\"reducedMotion\":false}", "fast: boolean expected")]
        public void BadSettingsAreMovedAside(string json, string message)
        {
            File.WriteAllText(SettingsPath, json);

            var settings = _store.LoadSettings();

            Assert.That(settings.Fast, Is.False);
            Assert.That(settings.ReducedMotion, Is.False);
            Assert.That(settings.Volume, Is.EqualTo(100));
            Assert.That(File.Exists(SettingsPath), Is.False);
            var problem = _store.Problems.Single();
            Assert.That(problem.File, Is.EqualTo(SettingsPath));
            Assert.That(problem.MovedTo, Does.StartWith(SettingsPath + ".").And.EndWith(".bak"));
            Assert.That(problem.Message, Does.StartWith(message));
            Assert.That(File.ReadAllText(problem.MovedTo), Is.EqualTo(json));
        }

        [Test]
        public void ASecondBadFileGetsAnotherName()
        {
            File.WriteAllText(SettingsPath, "first");
            _store.LoadSettings();
            File.WriteAllText(SettingsPath, "second");
            _store.LoadSettings();

            var moved = _store.Problems.Select(problem => problem.MovedTo).ToArray();
            Assert.That(moved, Has.Length.EqualTo(2));
            Assert.That(moved[1], Is.Not.EqualTo(moved[0]));
            Assert.That(File.ReadAllText(moved[0]), Is.EqualTo("first"));
            Assert.That(File.ReadAllText(moved[1]), Is.EqualTo("second"));
        }

        [Test]
        public void ALeftTemporaryFileIsNotReadAndGoesAwayAfterAWrite()
        {
            File.WriteAllText(SettingsPath + ".tmp", Settings);

            Assert.That(_store.LoadSettings().Fast, Is.False);
            Assert.That(_store.Problems, Is.Empty);

            File.WriteAllText(SettingsPath, Settings);
            Assert.That(_store.SaveSettings(new SettingsData { ReducedMotion = true }), Is.True);
            Assert.That(File.Exists(SettingsPath + ".tmp"), Is.False);
            Assert.That(Directory.GetFileSystemEntries(_root).Select(Path.GetFileName), Is.EqualTo(new[] { "settings.json" }));
            Assert.That(new SaveStore(_root).LoadSettings().ReducedMotion, Is.True);
        }

        [Test]
        public void ALockedFileStaysAndIsNotWrittenThisSession()
        {
            File.WriteAllText(SettingsPath, Settings);
            using (new FileStream(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.That(_store.LoadSettings().Fast, Is.False);
            }

            var problem = _store.Problems.Single();
            Assert.That(problem.File, Is.EqualTo(SettingsPath));
            Assert.That(problem.MovedTo, Is.Null);
            Assert.That(_store.SaveSettings(new SettingsData()), Is.False);
            Assert.That(File.ReadAllText(SettingsPath), Is.EqualTo(Settings));
        }

        [Test]
        public void AFailedWriteReturnsFalseAndLeavesNoTemporaryFile()
        {
            Directory.CreateDirectory(SettingsPath);

            Assert.That(_store.SaveSettings(new SettingsData { Fast = true }), Is.False);
            Assert.That(File.Exists(SettingsPath + ".tmp"), Is.False);
            Assert.That(Directory.Exists(SettingsPath), Is.True);
        }

        [Test]
        public void DecksAreWrittenListedAndDeleted()
        {
            Assert.That(_store.LoadDecks(), Is.Empty);
            var saved = _store.SaveDeck(DeckB, "Мая дружына", "Воин", new[] { new DeckEntry("KNZ-001", 2), new DeckEntry("NEU-003", 1) });
            _store.SaveDeck(DeckA, "Пустая", "Некромант", Array.Empty<DeckEntry>());

            Assert.That(saved.Source, Is.EqualTo("user"));
            Assert.That(saved.Class, Is.EqualTo(CardClass.Warrior));
            Assert.That(File.ReadAllText(Path.Combine(DecksPath, DeckB + ".json")), Is.EqualTo(
                "{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB +
                "\",\"name\":\"Мая дружына\",\"classId\":\"Воин\",\"counts\":{\"KNZ-001\":2,\"NEU-003\":1}}"));

            var decks = new SaveStore(_root).LoadDecks();
            Assert.That(decks.Select(deck => deck.DeckId), Is.EqualTo(new[] { DeckA, DeckB }));
            Assert.That(decks.Select(deck => deck.Source), Is.All.EqualTo("user"));
            Assert.That(decks[0].Cards, Is.Empty);
            Assert.That(decks[0].Class, Is.EqualTo(CardClass.Necromancer));
            Assert.That(decks[1].Name, Is.EqualTo("Мая дружына"));
            Assert.That(decks[1].Cards.Select(entry => $"{entry.CardId}x{entry.Count}"), Is.EqualTo(new[] { "KNZ-001x2", "NEU-003x1" }));

            _store.SaveDeck(DeckB, "Іншая", "Чернокнижник", new[] { new DeckEntry("NEU-003", 3) });
            Assert.That(_store.LoadDecks().Single(deck => deck.DeckId == DeckB).Cards.Single().Count, Is.EqualTo(3));

            Assert.That(_store.DeleteDeck(DeckA), Is.True);
            Assert.That(_store.DeleteDeck(DeckA), Is.False);
            Assert.That(_store.DeleteDeck(DeckC), Is.False);
            Assert.That(_store.LoadDecks().Select(deck => deck.DeckId), Is.EqualTo(new[] { DeckB }));
            Assert.That(_store.Problems, Is.Empty);
        }

        [Test]
        public void NewDeckIdsAreValidAndDifferent()
        {
            var first = SaveStore.NewDeckId();
            var second = SaveStore.NewDeckId();

            Assert.That(first, Does.Match("^user-[0-9a-f]{32}$"));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(_store.SaveDeck(first, "N", "Воин", Array.Empty<DeckEntry>()), Is.Not.Null);
        }

        [TestCase(null, "N", "Воин", "KNZ-001", 1)]
        [TestCase("sample-warrior", "N", "Воин", "KNZ-001", 1)]
        [TestCase("user-0000000000000000000000000000000G", "N", "Воин", "KNZ-001", 1)]
        [TestCase("user-00000000000000000000000000000001.json", "N", "Воин", "KNZ-001", 1)]
        [TestCase("../settings", "N", "Воин", "KNZ-001", 1)]
        [TestCase(DeckA, null, "Воин", "KNZ-001", 1)]
        [TestCase(DeckA, "   ", "Воин", "KNZ-001", 1)]
        [TestCase(DeckA, "1234567890123456789012345678901234567890123456789012345678901", "Воин", "KNZ-001", 1)]
        [TestCase(DeckA, "N", "Нейтральная", "KNZ-001", 1)]
        [TestCase(DeckA, "N", "Маг", "KNZ-001", 1)]
        [TestCase(DeckA, "N", null, "KNZ-001", 1)]
        [TestCase(DeckA, "N", "Воин", "", 1)]
        [TestCase(DeckA, "N", "Воин", null, 1)]
        [TestCase(DeckA, "N", "Воин", "KNZ-001", 0)]
        [TestCase(DeckA, "N", "Воин", "KNZ-001", 31)]
        public void BadDeckArgumentsThrow(string deckId, string name, string classId, string cardId, int count)
        {
            Assert.Throws(Is.InstanceOf<ArgumentException>(),
                () => _store.SaveDeck(deckId, name, classId, new[] { new DeckEntry(cardId, count) }));
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
        }

        [Test]
        public void RepeatedCardsAndBadDeleteIdsThrow()
        {
            Assert.Throws<ArgumentException>(() =>
                _store.SaveDeck(DeckA, "N", "Воин", new[] { new DeckEntry("KNZ-001", 1), new DeckEntry("KNZ-001", 1) }));
            Assert.Throws<ArgumentException>(() => _store.DeleteDeck("../settings"));
            Assert.That(_store.SaveDeck(DeckA, new string('N', 60), "Воин", new[] { new DeckEntry("KNZ-001", 30) }), Is.Not.Null);
        }

        [Test]
        public void ADeckIdWithALineEndIsRefused()
        {
            Assert.Throws<ArgumentException>(() => _store.SaveDeck(DeckA + "\n", "N", "Воин", Array.Empty<DeckEntry>()));
            Assert.Throws<ArgumentException>(() => _store.DeleteDeck(DeckA + "\n"));
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
        }

        [Test]
        public void ALockedDeckIsNotDeletedThisSession()
        {
            _store.SaveDeck(DeckA, "A", "Воин", Array.Empty<DeckEntry>());
            var path = Path.Combine(DecksPath, DeckA + ".json");
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.That(_store.LoadDecks(), Is.Empty);

            Assert.That(_store.Problems.Single().MovedTo, Is.Null);
            Assert.That(_store.DeleteDeck(DeckA), Is.False);
            Assert.That(File.Exists(path), Is.True);
        }

        // A delete after the end of a battle may fail: the finished state written before it is not continued.
        [Test]
        public void AFinishedBattleThatCouldNotBeDeletedIsNotContinued()
        {
            var save = Battle();
            for (var turn = 0; turn < 200 && save.Engine.State.Phase == BattlePhase.Battle; turn++)
                foreach (var unused in save.Engine.BotTurn(save.Engine.State.Turn))
                {
                }
            Assert.That(save.Engine.State.Phase, Is.EqualTo(BattlePhase.Ended));

            _store.SaveBattleLater(save);
            Assert.That(_store.FlushBattle(), Is.True);
            using (new FileStream(BattlePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                _store.DeleteBattle();
                Assert.That(File.Exists(BattlePath), Is.True);
            }

            Assert.That(_store.LoadBattle(_data), Is.Null);
            Assert.That(File.Exists(BattlePath), Is.False);
            Assert.That(_store.Problems, Is.Empty);
        }

        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckC + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":{}}", "deckId: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":2,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":{}}", "version: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\" \",\"classId\":\"Воин\",\"counts\":{}}", "name: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Нейтральная\",\"counts\":{}}", "classId: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":{\"KNZ-001\":31}}", "counts.KNZ-001: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":{\"KNZ-001\":1,\"KNZ-001\":2}}", "counts")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":[]}", "counts: ")]
        [TestCase("{\"format\":\"mythical-wars-deck\",\"version\":1,\"deckId\":\"" + DeckB + "\",\"name\":\"N\",\"classId\":\"Воин\",\"counts\":{},\"heroName\":null}", "heroName: unknown field")]
        public void ABadDeckFileIsMovedAsideAndTheOthersAreRead(string json, string message)
        {
            _store.SaveDeck(DeckA, "A", "Воин", new[] { new DeckEntry("KNZ-001", 1) });
            var bad = Path.Combine(DecksPath, DeckB + ".json");
            File.WriteAllText(bad, json);

            var decks = _store.LoadDecks();

            Assert.That(decks.Select(deck => deck.DeckId), Is.EqualTo(new[] { DeckA }));
            var problem = _store.Problems.Single();
            Assert.That(problem.File, Is.EqualTo(bad));
            Assert.That(problem.Message, Does.StartWith(message));
            Assert.That(File.Exists(bad), Is.False);
            Assert.That(File.ReadAllText(problem.MovedTo), Is.EqualTo(json));
            Assert.That(new SaveStore(_root).LoadDecks().Select(deck => deck.DeckId), Is.EqualTo(new[] { DeckA }));
        }

        [Test]
        public void BackupAndTemporaryFilesInDecksAreSkipped()
        {
            _store.SaveDeck(DeckA, "A", "Воин", Array.Empty<DeckEntry>());
            File.WriteAllText(Path.Combine(DecksPath, DeckB + ".json.20261126-120000.bak"), "broken");
            File.WriteAllText(Path.Combine(DecksPath, DeckC + ".json.tmp"), "broken");

            Assert.That(_store.LoadDecks().Select(deck => deck.DeckId), Is.EqualTo(new[] { DeckA }));
            Assert.That(_store.Problems, Is.Empty);
            Assert.That(Directory.GetFiles(DecksPath), Has.Length.EqualTo(3));
        }

        [Test]
        public void NoBattleGivesNullWithoutAFile()
        {
            Assert.That(_store.LoadBattle(_data), Is.Null);
            _store.DeleteBattle();

            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
            Assert.That(_store.Problems, Is.Empty);
        }

        [Test]
        public void ABattleIsWrittenReadBackAndDeleted()
        {
            var save = Battle();

            Assert.That(_store.SaveBattle(save), Is.True);
            var loaded = new SaveStore(_root).LoadBattle(_data);
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.ToJson(), Is.EqualTo(save.ToJson()));
            Assert.That(File.ReadAllText(BattlePath), Is.EqualTo(save.ToJson()));
            Assert.That(File.ReadAllBytes(BattlePath).Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "UTF-8 without BOM");

            _store.DeleteBattle();
            Assert.That(File.Exists(BattlePath), Is.False);
            Assert.That(_store.LoadBattle(_data), Is.Null);
            Assert.That(_store.Problems, Is.Empty);
        }

        [Test]
        public void AFinishedBattleIsDeletedOnLoad()
        {
            var root = JObject.Parse(Battle().ToJson());
            root["state"]["phase"] = "ended";
            root["state"]["winner"] = "draw";
            File.WriteAllText(BattlePath, root.ToString(Newtonsoft.Json.Formatting.None));

            Assert.That(_store.LoadBattle(_data), Is.Null);
            Assert.That(File.Exists(BattlePath), Is.False);
            Assert.That(Directory.GetFileSystemEntries(_root), Is.Empty);
            Assert.That(_store.Problems, Is.Empty);
        }

        [TestCase("{\"format\":\"mythical-wars-unity-battle\"", "")]
        [TestCase("{\"format\":\"mythical-wars-unity-battle\",\"version\":2}", "")]
        [TestCase("unknown card", "state.cards[0]: unknown card")]
        public void ABadBattleIsMovedAside(string json, string message)
        {
            if (json == "unknown card")
            {
                var root = JObject.Parse(Battle().ToJson());
                root["state"]["cards"][0] = "XXX-999";
                json = root.ToString(Newtonsoft.Json.Formatting.None);
            }
            File.WriteAllText(BattlePath, json);

            Assert.That(_store.LoadBattle(_data), Is.Null);

            Assert.That(File.Exists(BattlePath), Is.False);
            var problem = _store.Problems.Single();
            Assert.That(problem.File, Is.EqualTo(BattlePath));
            Assert.That(problem.MovedTo, Does.StartWith(BattlePath + ".").And.EndWith(".bak"));
            Assert.That(problem.Message, Does.StartWith(message));
            Assert.That(File.ReadAllText(problem.MovedTo), Is.EqualTo(json));
            Assert.That(_store.SaveBattle(Battle()), Is.True);
            Assert.That(File.ReadAllText(problem.MovedTo), Is.EqualTo(json));
        }

        [Test]
        public void ALaterWriteKeepsTheStateOfTheRequest()
        {
            var save = Battle();
            var requested = save.ToJson();

            _store.SaveBattleLater(save);
            save.Engine.EndTurn(save.Engine.State.Turn);

            Assert.That(save.ToJson(), Is.Not.EqualTo(requested));
            Assert.That(_store.FlushBattle(), Is.True);
            Assert.That(File.ReadAllText(BattlePath), Is.EqualTo(requested));
            Assert.That(File.Exists(BattlePath + ".tmp"), Is.False);
        }

        [Test]
        public void TheLastOfManyLaterWritesStays()
        {
            var save = Battle();
            string requested = null;
            for (var i = 0; i < 6; i++)
            {
                requested = save.ToJson();
                _store.SaveBattleLater(save);
                save.Engine.EndTurn(save.Engine.State.Turn);
            }

            Assert.That(_store.FlushBattle(), Is.True);
            Assert.That(File.ReadAllText(BattlePath), Is.EqualTo(requested));
        }

        [Test]
        public void LoadAndDeleteWaitForALaterWrite()
        {
            var save = Battle();
            var requested = save.ToJson();

            _store.SaveBattleLater(save);
            Assert.That(_store.LoadBattle(_data).ToJson(), Is.EqualTo(requested));

            _store.SaveBattleLater(save);
            _store.DeleteBattle();
            Assert.That(File.Exists(BattlePath), Is.False);
            Assert.That(_store.FlushBattle(), Is.True);
            Assert.That(File.Exists(BattlePath), Is.False);
        }

        [Test]
        public void AFailedLaterWriteIsToldOnce()
        {
            // A folder in the place of the temporary file makes the write fail.
            Directory.CreateDirectory(BattlePath + ".tmp");

            _store.SaveBattleLater(Battle());
            Assert.That(_store.LoadBattle(_data), Is.Null);

            Assert.That(_store.BattleWriteFailed, Is.True);
            Assert.That(_store.FlushBattle(), Is.False);
            Assert.That(_store.BattleWriteFailed, Is.False);
            Assert.That(_store.FlushBattle(), Is.True);
            Assert.That(File.Exists(BattlePath), Is.False);

            Directory.Delete(BattlePath + ".tmp");
            _store.SaveBattleLater(Battle());
            Assert.That(_store.FlushBattle(), Is.True);
            Assert.That(File.Exists(BattlePath), Is.True);
        }

        [Test]
        public void ALaterWriteKeepsABlockedFile()
        {
            File.WriteAllText(BattlePath, "locked");
            using (new FileStream(BattlePath, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.That(_store.LoadBattle(_data), Is.Null);

            _store.SaveBattleLater(Battle());

            Assert.That(_store.FlushBattle(), Is.False);
            Assert.That(File.ReadAllText(BattlePath), Is.EqualTo("locked"));
            Assert.That(_store.Problems.Single().MovedTo, Is.Null);
        }

        private BattleSave Battle()
        {
            var engine = BattleEngine.Create(_data, _data.Decks[0], _data.Decks[1], new BattleOptions { Seed = 11, FirstPlayer = 1, Hour = 20 });
            engine.ConfirmMulligan();
            return new BattleSave(engine, _data.Decks[0], _data.Decks[1]);
        }

        private static string Lower(bool value)
        {
            return value ? "true" : "false";
        }
    }
}
