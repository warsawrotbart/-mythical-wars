using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    internal enum MapLocationKind
    {
        Training,
        Stronghold,
        Closed,
    }

    internal sealed class MapLocation
    {
        public string Id { get; }
        public string Name { get; }
        public Rect Label { get; }
        public MapLocationKind Kind { get; }
        public string Line { get; }
        public string Action { get; }
        public string QuestId { get; }

        internal MapLocation(string id, string name, Rect label, MapLocationKind kind, string line, string action, string questId)
        {
            Id = id;
            Name = name;
            Label = label;
            Kind = kind;
            Line = line;
            Action = action;
            QuestId = questId;
        }
    }

    // The places of the world map: names as painted on the signs, the signs in pixels of the source picture (top left).
    internal static class WorldMapLocations
    {
        public const string StartId = "camp";

        private const string ClosedLine = "Путь сюда пока закрыт";

        // The order of the signs in export_unity_world_map.py; the rectangles are x0, y0, x1, y1 there.
        private static readonly MapLocation[] Locations =
        {
            Closed("hut", "Хата вяшчунні", 62, 309, 201, 346),
            new MapLocation("polatsk", "Полацк", Sign(582, 236, 693, 274), MapLocationKind.Stronghold,
                "Оплот: коллекция и колоды.", "Коллекция", null),
            new MapLocation("camp", "Трэніровачны лагер", Sign(581, 353, 752, 390), MapLocationKind.Training,
                "Тут пачынаецца шлях дружынніка.", "В бой", "Q010"),
            Closed("vargin", "Урочышча Варгіна", 1074, 174, 1246, 211),
            Closed("rusalki", "Русалкі", 1137, 308, 1227, 344),
            Closed("mill", "Стары млын", 65, 518, 194, 554),
            Closed("ekiman", "Вёска Экімань", 438, 541, 584, 578),
            Closed("robbers", "Разбойніцкі лес", 904, 504, 1047, 541),
        };

        public static IReadOnlyList<MapLocation> All => Locations;

        public static MapLocation Find(string id)
        {
            foreach (var location in Locations)
                if (location.Id == id)
                    return location;
            return null;
        }

        private static MapLocation Closed(string id, string name, float x0, float y0, float x1, float y1)
        {
            return new MapLocation(id, name, Sign(x0, y0, x1, y1), MapLocationKind.Closed, ClosedLine, null, null);
        }

        private static Rect Sign(float x0, float y0, float x1, float y1)
        {
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
