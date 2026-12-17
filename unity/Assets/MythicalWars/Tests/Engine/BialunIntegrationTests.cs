using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class BialunIntegrationTests
    {
        [TestCase(12)]
        [TestCase(22)]
        public void BialunHasTauntAndHealsOnlyAlliesWithoutDrawing(int hour)
        {
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            var card = data.CardsById["NEU-036"];
            Assert.That(card.CostValue, Is.EqualTo(5));
            Assert.That(card.Attack, Is.EqualTo(2));
            Assert.That(card.Health, Is.EqualTo(8));
            Assert.That(card.Rarity, Is.EqualTo(CardRarity.Epic));
            Assert.That(DeckRules.CopyLimit(card), Is.EqualTo(1));
            var deck = data.Decks.Single(d => d.DeckId == "D_VARGIN");
            Assert.That(DeckRules.Check(deck, data).Ok, Is.True);
            var e = BattleEngine.Create(data, deck, deck, new BattleOptions { FirstPlayer = 0, Seed = 41, Hour = hour });
            Assert.That(e.ConfirmMulligan().Ok);
            var owner = e.State.Players[0];
            var enemy = e.State.Players[1];
            owner.Mana = 10;
            owner.Health = 21;
            enemy.Health = 20;
            var hurt = new Minion { Uid = "ally", CardId = "NEU-036", Health = 2, MaxHealth = 10, Attack = 1 };
            var capped = new Minion { Uid = "capped", CardId = "NEU-036", Health = 3, MaxHealth = 4, Attack = 1 };
            var other = new Minion { Uid = "enemy", CardId = "NEU-036", Health = 2, MaxHealth = 10, Attack = 1 };
            owner.BoardList.Add(hurt);
            owner.BoardList.Add(capped);
            enemy.BoardList.Add(other);
            var before = owner.Deck.Count;
            var hand = new HandCard("test-bialun", "NEU-036");
            owner.HandList.Add(hand);
            Assert.That(e.PlayCard(0, hand.Uid).Ok);
            Assert.That(owner.Mana, Is.EqualTo(5));
            var bialun = owner.Board.Single(m => m.Uid != hurt.Uid && m.Uid != capped.Uid);
            Assert.That(bialun.Taunt, Is.True);
            Assert.That(bialun.Attack, Is.EqualTo(2));
            Assert.That(bialun.Health, Is.EqualTo(8));
            Assert.That(hurt.Health, Is.EqualTo(7));
            Assert.That(capped.Health, Is.EqualTo(4));
            Assert.That(owner.Health, Is.EqualTo(26));
            Assert.That(enemy.Health, Is.EqualTo(20));
            Assert.That(other.Health, Is.EqualTo(2));
            Assert.That(owner.Deck.Count, Is.EqualTo(before));
        }
    }
}
