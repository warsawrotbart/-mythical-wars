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
    public sealed class BattleAnimationTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void PreviewRunsRealAttackAndDeathrattle(bool hero)
        {
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            var sample = BattleAnimationSample.Create(data, hero);
            var events = sample.Steps.Select(s => s.Kind).ToList();
            Assert.That(events.IndexOf(BattleStepKind.Attack), Is.GreaterThan(events.IndexOf(BattleStepKind.CardPlayed)));
            Assert.That(events.IndexOf(BattleStepKind.Death), Is.GreaterThan(events.IndexOf(BattleStepKind.Damage)));
            Assert.That(sample.Battle.State.Players[0].Board.Select(m => m.CardId), Is.EqualTo(new[] { "TKN-023", "TKN-023" }));
        }

        [UnityTest]
        public IEnumerator HeroAndCreaturePreviewReturnToMenu()
        {
            EditorSceneManager.OpenScene("Assets/MythicalWars/Scenes/Boot.unity");
            yield return new EnterPlayMode();
            yield return null;
            foreach (var menu in new[] { "Preview creature battle", "Preview hero attack" })
            {
                Assert.That(EditorApplication.ExecuteMenuItem("Mythical Wars/Animation/" + menu));
                var host = GameObject.Find("Battle preview");
                Assert.That(host, Is.Not.Null);
                var end = Time.realtimeSinceStartup + 35;
                bool summoned = false, number = false, twoRobbers = false;
                while (host != null && Time.realtimeSinceStartup < end)
                {
                    var units = host.GetComponentsInChildren<MinionView>();
                    summoned |= units.Any(m => m.CardId == "ROG-010");
                    number |= host.transform.Find("Effects/Number") != null;
                    twoRobbers |= units.Count(m => m.CardId == "TKN-023") == 2;
                    yield return null;
                }
                Assert.That(summoned && number && twoRobbers && host == null, Is.True, menu);
            }
            yield return new ExitPlayMode();
        }
    }
}
