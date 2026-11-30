using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class WorldMapLocationsTests
    {
        [Test]
        public void EightPlacesWithUniqueIds()
        {
            var ids = WorldMapLocations.All.Select(location => location.Id).ToList();

            Assert.That(ids, Has.Count.EqualTo(8));
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void TheCampIsTheOnlyTrainingWithQ010()
        {
            var training = WorldMapLocations.All.Where(location => location.Kind == MapLocationKind.Training).ToList();

            Assert.That(training, Has.Count.EqualTo(1));
            Assert.That(training[0].Id, Is.EqualTo("camp"));
            Assert.That(training[0].Name, Is.EqualTo("Трэніровачны лагер"));
            Assert.That(training[0].QuestId, Is.EqualTo("Q010"));
            Assert.That(training[0].Line, Is.EqualTo("Тут пачынаецца шлях дружынніка."));
            Assert.That(training[0].Action, Is.EqualTo("В бой"));
        }

        [Test]
        public void PolatskIsTheOnlyStrongholdWithoutAQuest()
        {
            var strongholds = WorldMapLocations.All.Where(location => location.Kind == MapLocationKind.Stronghold).ToList();

            Assert.That(strongholds, Has.Count.EqualTo(1));
            Assert.That(strongholds[0].Id, Is.EqualTo("polatsk"));
            Assert.That(strongholds[0].Name, Is.EqualTo("Полацк"));
            Assert.That(strongholds[0].QuestId, Is.Null);
            Assert.That(strongholds[0].Line, Is.EqualTo("Оплот: коллекция и колоды."));
            Assert.That(strongholds[0].Action, Is.EqualTo("Коллекция"));
        }

        [Test]
        public void SixClosedPlacesHaveNoButton()
        {
            var closed = WorldMapLocations.All.Where(location => location.Kind == MapLocationKind.Closed).ToList();

            Assert.That(closed, Has.Count.EqualTo(6));
            foreach (var location in closed)
            {
                Assert.That(location.Line, Is.EqualTo("Путь сюда пока закрыт"), location.Id);
                Assert.That(location.Action, Is.Null, location.Id);
                Assert.That(location.QuestId, Is.Null, location.Id);
            }
        }

        [Test]
        public void SignsLieInsideTheMapAndApart()
        {
            var map = new Rect(0, 0, WorldMapLayout.SourceWidth, WorldMapLayout.SourceHeight);
            var all = WorldMapLocations.All;
            for (var i = 0; i < all.Count; i++)
            {
                var label = all[i].Label;
                Assert.That(label.width, Is.GreaterThan(0), all[i].Id);
                Assert.That(label.height, Is.GreaterThan(0), all[i].Id);
                Assert.That(map.Contains(label.min) && map.Contains(label.max), Is.True, all[i].Id);
                for (var j = i + 1; j < all.Count; j++)
                    Assert.That(label.Overlaps(all[j].Label), Is.False, all[i].Id + " / " + all[j].Id);
            }
        }

        [Test]
        public void FindKnowsTheStartAndNotAStranger()
        {
            Assert.That(WorldMapLocations.Find(WorldMapLocations.StartId), Is.Not.Null);
            Assert.That(WorldMapLocations.Find(WorldMapLocations.StartId).Id, Is.EqualTo(WorldMapLocations.StartId));
            Assert.That(WorldMapLocations.Find("nowhere"), Is.Null);
            Assert.That(WorldMapLocations.Find(null), Is.Null);
        }
    }
}
