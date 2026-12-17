using System.Collections;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace MythicalWars.Game.Tests
{
    public sealed class BattleVfxTests
    {
        private static CardData Data() => CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(
            "Assets/MythicalWars/Data/card-data.json").text);

        [TestCase(0)]
        [TestCase(1)]
        public void CounselDoesNotExposeHiddenIdentity(int owner)
        {
            var sample = BattleAnimationSample.Magic(Data(), true, owner);
            var draw = sample.Steps.Single(s => s.Kind == BattleStepKind.Draw && s.Source == "KNZ-060");
            Assert.That(draw.CardId == null, Is.EqualTo(owner == 1));
            Assert.That(sample.Battle.State.Players[owner].Hand.Count, Is.EqualTo(1));
        }

        [Test]
        public void PowersUseBothTimesAndLassoLeavesAVisibleState()
        {
            var sample = BattleAnimationSample.Magic(Data(), false);
            var powers = sample.Steps.Where(s => s.Kind == BattleStepKind.HeroPower)
                .Select(s => s.After.Sides[s.Owner].PowerId);
            Assert.That(powers, Is.EqualTo(new[] { HeroPowerId.YaromirSword, HeroPowerId.YaromirShield,
                HeroPowerId.ShishBlade, HeroPowerId.ShishLasso }));
            Assert.That(sample.Battle.Snapshot().Sides[0].Board.Single().Tethered);
            sample.Battle.EndTurn(1);
            sample.Battle.EndTurn(0);
            Assert.That(sample.Battle.Snapshot().Sides[0].Board.Single().Tethered, Is.False);
        }

        [UnityTest]
        public IEnumerator LivingPortraits()
        {
            EditorSceneManager.OpenScene("Assets/MythicalWars/Scenes/Boot.unity");
            yield return new EnterPlayMode();
            yield return null;
            Assert.That(EditorApplication.ExecuteMenuItem("Mythical Wars/Animation/Preview living creatures"));
            yield return null;
            var views = GameObject.Find("Living creatures").GetComponentsInChildren<MinionView>().OrderBy(v => v.Uid).ToArray();
            Assert.That(views.Length, Is.EqualTo(7));
            bool Active(int index, string path) =>
                views[index].Body.Find(path).GetComponent<UnityEngine.UI.Image>().enabled;
            Assert.That(Active(0, "Glow"));
            Assert.That(views[0].Body.Find("Marks/Attack ready"), Is.Null);
            Assert.That(Active(1, "Frozen aura"));
            Assert.That(Active(2, "Poison aura") && !Active(2, "Infection aura"));
            Assert.That(!Active(3, "Poison aura") && Active(3, "Infection aura"));
            Assert.That(Active(4, "Poison aura") && Active(4, "Infection aura"));
            Assert.That(views[4].Body.Find("Marks/Poison"), Is.Null);
            Assert.That(views[4].Body.Find("Marks/Infection"), Is.Null);
            Assert.That(Active(5, "Lasso"));
            Assert.That(views[6].Body.Find("Legendary glint"), Is.Not.Null);
            views[0].Pointer.Hovered(true);
            yield return new WaitForSecondsRealtime(.32f);
            Assert.That(views[1].Body.Find("Portrait mask/Portrait").localScale, Is.EqualTo(Vector3.one));
            if (!GameSettings.ReducedMotion)
                Assert.That(views[0].Body.Find("Portrait mask/Portrait").localScale.x, Is.GreaterThan(1.05f));
            Assert.That(views[0].Body.localScale, Is.EqualTo(Vector3.one));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PlayAllMagicPreviews()
        {
            EditorSceneManager.OpenScene("Assets/MythicalWars/Scenes/Boot.unity");
            yield return new EnterPlayMode();
            yield return null;
            foreach (var command in new[] { "hero powers", "fathers counsel", "VFX library" })
            {
                Assert.That(EditorApplication.ExecuteMenuItem("Mythical Wars/Animation/Preview " + command));
                var host = GameObject.Find(command == "VFX library" ? "VFX preview" : "Battle preview");
                Assert.That(host, Is.Not.Null);
                var until = Time.realtimeSinceStartup + 55;
                bool observed = false;
                while (host != null && Time.realtimeSinceStartup < until)
                {
                    if (command == "hero powers")
                        observed |= host.GetComponentsInChildren<UnityEngine.UI.Image>().Any(x => x.name == "Lasso" && x.enabled);
                    else if (command == "fathers counsel")
                        observed |= host.GetComponentsInChildren<CardView>().Count(x => x.CardId?.StartsWith("TKN-") == true) == 7;
                    else
                        observed |= host.transform.Find("Effect name").GetComponent<TMPro.TextMeshProUGUI>().text.StartsWith("VFX-020");
                    yield return null;
                }
                Assert.That(observed && host == null, Is.True, command);
            }
            yield return new ExitPlayMode();
        }
    }
}
