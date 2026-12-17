using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class TrapAnimationTests
    {
        [UnityTest]
        public IEnumerator BothTrapPreviewsShowAnUnmaskedFaceAndCleanUp()
        {
            EditorSceneManager.OpenScene("Assets/MythicalWars/Scenes/Boot.unity");
            yield return new EnterPlayMode();
            yield return null;
            var timing = Resources.Load<BattleAnimationSettings>("BattleAnimationSettings");
            Assert.That(timing, Is.Not.Null);
            foreach (var mine in new[] { true, false })
            {
                var menu = "Mythical Wars/Animation/" + (mine ? "Preview own armor trap" : "Preview enemy guard trap");
                Assert.That(EditorApplication.ExecuteMenuItem(menu), Is.True);
                var host = GameObject.Find("Trap preview");
                Assert.That(host, Is.Not.Null);
                var initial = host.GetComponentInChildren<CardView>();
                Assert.That(initial.CardId, Is.EqualTo(mine ? "ARC-021" : null));
                Assert.That(initial.transform.Find("Back").GetComponent<Image>().enabled, Is.EqualTo(!mine));
                float visible = 0;
                var end = Time.realtimeSinceStartup + 24;
                while (host != null && Time.realtimeSinceStartup < end)
                {
                    if (host.transform.Find("Trap shade") != null)
                    {
                        var card = host.GetComponentInChildren<CardView>();
                        if (card != null && !card.transform.Find("Back").GetComponent<Image>().enabled)
                        {
                            Assert.That(card.CardId, Is.EqualTo(mine ? "ARC-021" : "ARC-022"));
                            Assert.That(card.transform.Find("Layered face").gameObject.activeSelf);
                            visible += Time.deltaTime;
                        }
                    }
                    yield return null;
                }
                Assert.That(host == null);
                Assert.That(visible, Is.GreaterThanOrEqualTo(timing.readTime - .1f));
            }
            yield return new ExitPlayMode();
        }
    }
}
