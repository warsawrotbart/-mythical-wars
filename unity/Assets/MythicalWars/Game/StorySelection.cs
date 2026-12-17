using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class StorySelection
    {
        private const float FadeSeconds = .5f;
        private const float CardWidth = 660;
        private const float CardHeight = 216;
        private const float PortraitWidth = 640;
        private const float PortraitHeight = 200;
        private static readonly Rect DefaultFrameUv = new Rect(.016f, .12f, .968f, .76f);
        private static readonly Rect SelectedFrameUv = new Rect(0, .068f, 1, .864f);
        private static TMP_FontAsset _screenFont;
        private static readonly Color Gold = new Color32(245, 207, 151, 255);
        private static readonly Color Cream = new Color32(236, 214, 181, 255);

        private sealed class Story
        {
            public Story(string id, string background, string title, string description, string heroClass = null, int difficulty = 0)
            {
                Id = id;
                Background = background;
                Title = title;
                Description = description;
                HeroClass = heroClass;
                Difficulty = difficulty;
            }

            public string Id { get; }
            public string Background { get; }
            public string Title { get; }
            public string Description { get; }
            public string HeroClass { get; }
            public int Difficulty { get; }
            public bool Available => Id == "Warrior" && Application.CanStreamedLevelBeLoaded(GameBootstrap.RouteScenePath);
        }

        public static void Build(RectTransform page, bool hasRoute, Action back, Action<string> launch, Action<string> restart)
        {
            var sourceFont = Resources.Load<Font>("Story/SC02/CormorantGaramond-SemiBold");
            if (_screenFont == null && sourceFont != null)
                _screenFont = TMP_FontAsset.CreateFontAsset(sourceFont);

            var stories = new[]
            {
                new Story("Warrior", "Background_Warrior_V03",
                    L("История воина", "Гісторыя воіна", "Historia wojownika", "The warrior’s story"),
                    L("Юноша впервые встаёт на путь воина. Ему предстоит пройти испытания, обрести верных соратников и узнать цену чести, долга и свободы родной земли.",
                        "Юнак упершыню становіцца на шлях воіна. Яму трэба прайсці выпрабаванні, знайсці верных паплечнікаў і спазнаць цану гонару, абавязку і волі роднай зямлі.",
                        "Młodzieniec po raz pierwszy wkracza na drogę wojownika. Czekają go próby, wierni towarzysze i odkrycie ceny honoru, obowiązku i wolności ojczystej ziemi.",
                        "A young man takes his first steps as a warrior. Trials and loyal companions await as he learns the price of honor, duty, and his homeland’s freedom."),
                    L("Класс: Воин", "Клас: Воін", "Klasa: Wojownik", "Class: Warrior"), difficulty: 1),
                new Story("Witch", "Background_Witch_V02",
                    L("История ведуньи", "Гісторыя вядунні", "Historia wiedźmy", "The wise woman’s story"),
                    L("Ведунья прислушивается к голосам леса и идёт по следу загадки, которая нарушила покой родной земли.",
                        "Вядуння прыслухоўваецца да галасоў лесу і ідзе па следзе загадкі, што парушыла спакой роднай зямлі.",
                        "Wiedźma wsłuchuje się w głosy lasu i podąża tropem zagadki, która zakłóciła spokój jej ziemi.",
                        "A wise woman listens to the voices of the forest and follows a mystery that has disturbed her homeland.")),
                new Story("Warlock", "Background_Warlock",
                    L("История чернокнижника", "Гісторыя чарнакніжніка", "Historia czarnoksiężnika", "The warlock’s story"),
                    L("Чернокнижник ищет забытые знания и решает, какую цену готов заплатить за их силу.",
                        "Чарнакніжнік шукае забытыя веды і вырашае, якую цану гатовы заплаціць за іх сілу.",
                        "Czarnoksiężnik szuka zapomnianej wiedzy i musi rozstrzygnąć, jaką cenę zapłaci za jej moc.",
                        "A warlock seeks forgotten knowledge and must decide what price he will pay for its power."))
            };

            var backdrop = Ui.Rect("Backdrops", page, 0, 0, Ui.Width, Ui.Height);
            var backgrounds = new RawImage[stories.Length];
            var highlights = new RawImage[stories.Length];
            int selected = -1;
            var weights = Vector3.right;
            Tween fade = default;
            for (int i = 0; i < stories.Length; i++)
            {
                backgrounds[i] = Art(backdrop, stories[i].Background, 0, 0, Ui.Width, Ui.Height);
                SetBackgroundCover(backgrounds[i], stories[i].Id == "Warrior");
                backgrounds[i].enabled = i == 0;
            }
            Ui.Panel("TopShade", page, null, new Color(.03f, .025f, .02f, .32f), 0, 0, Ui.Width, 111);
            var heading = Heading(page, "Heading", L("Выбор истории", "Выбар гісторыі", "Wybór historii", "Choose a story"),
                65, 630, 17, 660, 85, false);
            heading.fontStyle = FontStyles.UpperCase;
            Ornament(page, 525, 36, 152, 45, new Rect(.14f, .66f, .48f, .26f));
            var rightKnot = Ornament(page, 1243, 36, 152, 45, new Rect(.14f, .66f, .48f, .26f));
            var knotUv = rightKnot.uvRect;
            rightKnot.uvRect = new Rect(knotUv.xMax, knotUv.y, -knotUv.width, knotUv.height);

            Ui.Panel("StoryListShade", page, EffectSprites.Shade, new Color(.028f, .026f, .024f, .68f), 22, 126, 794, 825);
            Ui.Panel("LeftRule", page, null, new Color(.74f, .55f, .30f, .53f), 46, 143, 1, 783);
            var border = Ornament(page, 30, 429, 34, 178, new Rect(.85f, .04f, .14f, .92f));
            border.color = new Color(1, 1, 1, .77f);
            Ornament(page, 38, 135, 192, 29);
            Ornament(page, 38, 930, 192, 29);

            var backArt = Art(page, "Button_Back", 37, 18, 346, 84, true);
            Hit(backArt, back);
            Heading(page, "Back", L("Назад", "Назад", "Wróć", "Back"), 31, 108, 27, 236, 62, false);

            Art(page, "Info_Panel", 1340, 224, 524, 566).color = new Color(1, 1, 1, .52f);
            var title = Heading(page, "StoryTitle", "", 56, 1340, 224, 524, 103);
            Rule(page, 1340, 346, 524, 26);
            var description = Heading(page, "Description", "", 31, 1350, 377, 504, 287);
            description.color = new Color32(239, 230, 216, 255);
            description.alignment = TextAlignmentOptions.TopLeft;

            var stats = Ui.Rect("StoryStats", page, 989, 723, 874, 77);
            Ui.Panel("StatsShade", stats, EffectSprites.Line, new Color(.04f, .035f, .027f, .69f), 0, 0, 874, 77);
            Rule(stats, 0, 0, 874, 16);
            Rule(stats, 0, 76, 874, 16);
            var sword = Icon(stats, 1, 25, 15, 48);
            var heroClass = Heading(stats, "Class", "", 30, 79, 10, 337, 56);
            Ui.Panel("StatsDivider", stats, null, new Color(.67f, .50f, .30f, .46f), 432, 17, 1, 43);
            Icon(stats, 0, 465, 14, 48, true);
            Heading(stats, "Difficulty", L("Сложность", "Складанасць", "Trudność", "Difficulty"),
                28, 520, 10, 182, 56);
            var stars = new RawImage[3];
            for (int i = 0; i < stars.Length; i++)
                stars[i] = Icon(stats, 2, 712 + i * 43, 18, 39, true);

            var startArt = Art(page, "Button_Start", 1040, 856, 720, 100, true);
            var startTexture = startArt.texture;
            var disabledTexture = Load("Button_Disabled");
            var start = Hit(startArt, () =>
            {
                if (selected >= 0 && stories[selected].Available)
                    launch(stories[selected].Id);
            });
            start.transition = Selectable.Transition.None;
            var startLabel = Heading(page, "Start", "", 40, 1100, 863, 600, 86, false);
            var unavailable = L("Недоступна", "Недаступная", "Niedostępna", "Unavailable");
            var restartArt = Art(page, "Button_Start", 1448, 870, 396, 72, true);
            restartArt.name = "Button_Restart";
            restartArt.uvRect = new Rect(.014f, .20f, .972f, .60f);
            restartArt.color = new Color(.82f, .75f, .66f);
            var restartButton = Hit(restartArt, () =>
            {
                if (selected >= 0 && stories[selected].Available && hasRoute)
                    restart(stories[selected].Id);
            });
            restartButton.transition = Selectable.Transition.None;
            var restartLabel = Heading(page, "Restart", L("Начать заново", "Пачаць нанова", "Zacznij od nowa", "Start over"),
                32, 1480, 873, 332, 66, false);

            for (int i = 0; i < stories.Length; i++)
            {
                var index = i;
                var story = stories[i];
                highlights[i] = BuildCard(page, story, unavailable, index, () => Select(index));
            }

            Select(0);

            void Blend(Vector3 value)
            {
                if (page == null)
                    return;
                weights = value;
                float coverage = 0;
                for (int i = stories.Length - 1; i >= 0; i--)
                {
                    float remaining = 1 - coverage;
                    float alpha = remaining > .0001f ? Mathf.Clamp01(value[i] / remaining) : 0;
                    backgrounds[i].enabled = alpha > .0001f;
                    backgrounds[i].color = new Color(1, 1, 1, alpha);
                    coverage += value[i];
                }
            }

            void Select(int index)
            {
                if (selected == index)
                    return;
                int previous = selected;
                selected = index;
                var story = stories[index];
                fade.Stop();
                for (int i = 0; i < stories.Length; i++)
                    highlights[i].enabled = i == index;

                var from = weights;
                var to = Vector3.zero;
                to[index] = 1;
                if (previous < 0 || GameSettings.ReducedMotion)
                    Blend(to);
                else
                    fade = Tween.Custom(0f, 1f, FadeSeconds,
                        t => Blend(Vector3.LerpUnclamped(from, to, t)), Ease.OutQuad, useUnscaledTime: true);

                title.text = story.Title;
                description.text = story.Description;
                heroClass.text = story.HeroClass ?? "";
                sword.enabled = story.HeroClass != null;
                stats.gameObject.SetActive(story.Difficulty > 0);
                for (int i = 0; i < stars.Length; i++)
                    stars[i].uvRect = IconCell(i < story.Difficulty ? 1 : 2, true);
                start.interactable = story.Available;
                startArt.texture = story.Available ? startTexture : disabledTexture;
                startArt.uvRect = story.Available ? new Rect(.014f, .20f, .972f, .60f)
                    : new Rect(.014f, .25f, .972f, .50f);
                bool canResume = story.Available && hasRoute;
                restartArt.gameObject.SetActive(canResume);
                restartLabel.gameObject.SetActive(canResume);
                startArt.rectTransform.sizeDelta = canResume ? new Vector2(396, 72) : new Vector2(720, 100);
                Ui.Place(startArt.rectTransform, canResume ? 1016 : 1040, canResume ? 870 : 856);
                startLabel.rectTransform.sizeDelta = canResume ? new Vector2(332, 66) : new Vector2(600, 86);
                Ui.Place(startLabel.rectTransform, canResume ? 1048 : 1100, canResume ? 873 : 863);
                startLabel.text = !story.Available ? unavailable : canResume
                    ? L("Продолжить", "Працягнуць", "Kontynuuj", "Continue")
                    : L("Начать историю", "Пачаць гісторыю", "Rozpocznij historię", "Start story");
            }
        }

        private static RawImage BuildCard(RectTransform parent, Story story, string unavailable, int index, Action select)
        {
            var card = Ui.Rect(story.Id, parent, 68, 170 + index * 255, CardWidth, CardHeight);
            var viewport = Ui.Rect("ArtViewport", card, 10, 8, PortraitWidth, PortraitHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            var portrait = Art(viewport, "StoryCard_" + story.Id, 0, 0, PortraitWidth, PortraitHeight);
            var (eyes, zoom) = story.Id switch
            {
                "Warrior" => (new Vector2(.238f, .153f), 1.22f),
                "Witch" => (new Vector2(.271f, .170f), 1.04f),
                _ => (new Vector2(.226f, .184f), 1.07f)
            };
            PlacePortrait(portrait, eyes, zoom);
            if (!story.Available)
                Art(viewport, "Overlay_Locked", 0, 0, PortraitWidth, PortraitHeight).color = new Color(1, 1, 1, .19f);

            var frame = Art(card, "Frame_Default", 0, 0, CardWidth, CardHeight);
            frame.uvRect = DefaultFrameUv;
            if (!story.Available)
                frame.color = new Color(.70f, .74f, .79f);
            var glow = Art(card, "Frame_Selected_Glow", -7, -8, CardWidth + 14, CardHeight + 16);
            glow.uvRect = SelectedFrameUv;

            var title = Heading(card, "Story", story.Title, 40, 320, 24, 310, 92);
            if (!story.Available)
                title.color = new Color32(209, 210, 208, 255);
            var divider = Rule(card, 320, 118, 310, 16);
            if (!story.Available)
            {
                divider.color = new Color(.74f, .75f, .76f);
                Icon(card, 0, 357, 140, 38).color = new Color(.78f, .79f, .80f);
            }
            else
                Ui.Panel("AvailabilityPlate", card, EffectSprites.Line, new Color(.15f, .23f, .15f, .81f), 371, 139, 218, 48);

            Heading(card, "Status", story.Available ? L("Доступна", "Даступная", "Dostępna", "Available") : unavailable,
                31, 394, 137, 199, 50, false);

            var area = Ui.Panel("Select", card, null, Color.clear, 0, 0, CardWidth, CardHeight, true);
            var button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => select());
            return glow;
        }

        private static void PlacePortrait(RawImage art, Vector2 eyes, float zoom)
        {
            float scale = Mathf.Max(PortraitWidth / art.texture.width, PortraitHeight / art.texture.height) * zoom;
            var size = new Vector2(art.texture.width, art.texture.height) * scale;
            var offset = new Vector2(145, 42) - Vector2.Scale(size, eyes);
            art.rectTransform.sizeDelta = size;
            Ui.Place(art.rectTransform, Mathf.Clamp(offset.x, PortraitWidth - size.x, 0),
                Mathf.Clamp(offset.y, PortraitHeight - size.y, 0));
        }

        private static void SetBackgroundCover(RawImage art, bool alignWarrior)
        {
            float scale = Mathf.Max(Ui.Width / art.texture.width, Ui.Height / art.texture.height);
            var size = new Vector2(art.texture.width, art.texture.height) * scale;
            art.rectTransform.sizeDelta = size;
            if (alignWarrior)
            {
                // Use the witch's eye line as the reference for the warrior's backdrop.
                size *= 1.13f;
                art.rectTransform.sizeDelta = size;
                var offset = new Vector2(Ui.Width * .725f, Ui.Height * .155f)
                    - Vector2.Scale(size, new Vector2(.646f, .196f));
                Ui.Place(art.rectTransform, Mathf.Clamp(offset.x, Ui.Width - size.x, 0),
                    Mathf.Clamp(offset.y, Ui.Height - size.y, 0));
                return;
            }

            Ui.Place(art.rectTransform, (Ui.Width - size.x) / 2, Ui.Height - size.y);
        }

        private static Texture2D Load(string name) => Resources.Load<Texture2D>("Story/SC02/SC02_" + name);

        private static RawImage Art(Transform parent, string name, float x, float y, float width, float height, bool raycast = false)
        {
            var art = Ui.Rect(name, parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            art.texture = Load(name);
            art.raycastTarget = raycast;
            return art;
        }

        private static RawImage Icon(Transform parent, int column, float x, float y, float size, bool lower = false)
        {
            var icon = Art(parent, "Icons_Atlas", x, y, size, size);
            icon.uvRect = IconCell(column, lower);
            return icon;
        }

        private static Rect IconCell(int column, bool lower) => new Rect(column / 3f, lower ? 0 : .5f, 1f / 3, .5f);

        private static RawImage Ornament(Transform parent, float x, float y, float width, float height, Rect? region = null)
        {
            var image = Art(parent, "Ornaments_Atlas", x, y, width, height);
            var uv = region ?? new Rect(0, .39f, .84f, .23f);
            image.uvRect = uv;
            float aspect = image.texture.width * uv.width / (image.texture.height * uv.height);
            float fittedWidth = Mathf.Min(width, height * aspect);
            float fittedHeight = fittedWidth / aspect;
            image.rectTransform.sizeDelta = new Vector2(fittedWidth, fittedHeight);
            Ui.Place(image.rectTransform, x + (width - fittedWidth) / 2, y + (height - fittedHeight) / 2);
            return image;
        }

        private static RawImage Rule(Transform parent, float x, float y, float width, float height)
        {
            Ui.Line(parent, x, y, width, new Color(.69f, .51f, .29f, .56f));
            return Ornament(parent, x + (width - 72) / 2, y - height / 2, 72, height,
                new Rect(.14f, .66f, .48f, .26f));
        }

        private static Button Hit(RawImage art, Action click)
        {
            var button = art.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            button.onClick.AddListener(() => click());
            return button;
        }

        private static TextMeshProUGUI Heading(Transform parent, string name, string text, int size,
            float x, float y, float width, float height, bool left = true)
        {
            var label = Ui.Title(name, parent, text, size, x, y, width, height, Gold);
            if (_screenFont != null)
                label.font = _screenFont;
            label.fontSharedMaterial = label.font.material;
            label.characterSpacing = 0;
            label.wordSpacing = 0;
            label.characterWidthAdjustment = 0;
            label.enableVertexGradient = false;
            label.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            return label;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, int size,
            float x, float y, float width, float height, bool left = true)
            => Ui.Text(name, parent, text, size, x, y, width, height, Cream,
                left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, outlined: false);

        private static string L(string ru, string be, string pl, string en) => CardLocalization.Text(ru, be, pl, en);
    }
}
