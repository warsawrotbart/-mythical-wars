using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class QuestPopupArt
    {
        private const string Root = "Story/QuestPopup/";
        private static readonly Dictionary<Texture2D, Sprite> ButtonSprites = new Dictionary<Texture2D, Sprite>();

        public static RawImage Picture(Transform parent, string name, float x, float y, float width, float height, bool raycast = false)
        {
            var image = Ui.Rect(name, parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(Root + name);
            image.raycastTarget = raycast;
            return image;
        }

        public static Button ActionButton(Transform parent, System.Action action)
        {
            var image = Ui.Image("QuestAction", parent, ButtonSprite("05_Button_Normal_Blank"), 98, 637, 324, 76, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var hover = ButtonSprite("06_Button_Hover_Blank");
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = hover,
                selectedSprite = hover,
                disabledSprite = ButtonSprite("07_Button_Disabled_Blank")
            };
            button.onClick.AddListener(() => action());
            return button;
        }

        private static Sprite ButtonSprite(string name)
        {
            var texture = Resources.Load<Texture2D>(Root + name);
            if (texture == null)
                return null;
            if (!ButtonSprites.TryGetValue(texture, out var sprite))
            {
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
                ButtonSprites.Add(texture, sprite);
            }
            return sprite;
        }

        public static void Illustration(RawImage image, string questId, Sprite dragon)
        {
            if (questId == "Q050")
            {
                Cover(image, Resources.Load<Texture2D>(Root + "02_Quest_Art_Mill"));
                return;
            }

            if (questId == "Q120" && dragon != null)
            {
                var cell = dragon.textureRect;
                Cover(image, dragon.texture, new Rect(cell.x / dragon.texture.width, cell.y / dragon.texture.height,
                    cell.width / dragon.texture.width, cell.height / dragon.texture.height));
                return;
            }

            int index = questId switch
            {
                "Q000" => 0, "Q005" => 1, "Q010" => 2, "Q020" => 3,
                "Q030" => 4, "Q040" => 5, "Q060" => 6, "Q070" => 7,
                "Q080" => 8, "Q090" => 9, "Q100" => 10, "Q130" => 11,
                _ => -1
            };
            if (index < 0)
            {
                Cover(image, null);
                return;
            }

            var atlas = Resources.Load<Texture2D>(Root + "QuestIllustrations");
            Cover(image, atlas, new Rect(index % 4 * .25f + .004f, (2 - index / 4) / 3f + .005f, .242f, 1f / 3 - .01f));
        }

        public static void Cover(RawImage image, Texture2D texture, Rect? region = null)
        {
            image.texture = texture;
            image.enabled = texture != null;
            if (texture == null)
                return;
            var source = region ?? new Rect(0, 0, 1, 1);
            var size = image.rectTransform.sizeDelta;
            var ratio = texture.width * source.width / (texture.height * source.height) / (size.x / size.y);
            var width = source.width * Mathf.Min(1, 1 / ratio);
            var height = source.height * Mathf.Min(1, ratio);
            image.uvRect = new Rect(source.center.x - width / 2, source.center.y - height / 2, width, height);
        }
    }
}
