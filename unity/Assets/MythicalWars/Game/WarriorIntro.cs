using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace MythicalWars.Game
{
    [Serializable]
    internal sealed class WarriorIntro
    {
        private const string Root = "Story/SC03/";

        [SerializeField, Min(0)] private float _fadeOut = .8f;
        [SerializeField, Min(0)] private float _fadeIn = 1.2f;
        [SerializeField, Min(0)] private float _openingSeconds = 2.2f;
        private AudioSource _score;
        private InputAction _advance;
        private bool _pendingPress;
        public Vector2 PressPosition { get; private set; }
        public bool ConsumePress()
        {
            var pressed = _pendingPress;
            _pendingPress = false;
            return pressed;
        }

        public void EnableInput()
        {
            DisableInput();
            _advance = new InputAction("Advance intro", InputActionType.Button);
            _advance.AddBinding("<Mouse>/leftButton");
            _advance.AddBinding("<Touchscreen>/primaryTouch/press");
            _advance.AddBinding("<Keyboard>/space");
            _advance.performed += OnPress;
            _advance.Enable();
        }

        public void DisableInput()
        {
            if (_score)
            {
                _score.Stop();
                _score = null;
                Sound.SetMusic(GameSettings.MusicEnabled, GameSettings.MusicVolume);
            }
            _advance?.Dispose();
            _advance = null;
            _pendingPress = false;
        }

        private void OnPress(InputAction.CallbackContext context)
        {
            PressPosition = context.control.device is Pointer pointer ? pointer.position.ReadValue() : Vector2.zero;
            _pendingPress = true;
        }

        public float FadeOut => _fadeOut;
        public float FadeIn => _fadeIn;

        private static readonly string[] Frames =
        {
            "Farewell"
        };

        internal static readonly string[] PanelArt =
        {
            "SC03_UI_01_Dialogue_Background", "SC03_UI_02_Dialogue_Frame",
            "SC03_UI_03_Corner_Ornament", "SC03_UI_04_Speaker_Ornament",
            "SC03_UI_05_Name_Divider", "SC03_UI_06_Button_Normal",
            "SC03_UI_07_Button_Hover", "SC03_UI_08_Button_Pressed"
        };

        internal sealed class Assets
        {
            public Texture2D[] Frames = new Texture2D[WarriorIntro.Frames.Length];
            public AudioClip Music;
            public Dictionary<string, StoryDialogueDatabase.Line> Lines;

        }

        public IEnumerator Load(Action<Assets> ready, Action<Exception> failed)
        {
            var frames = Array.ConvertAll(Frames, name => Resources.LoadAsync<Texture2D>(Root + name));
            var music = Resources.LoadAsync<AudioClip>(Root + "Threshold");
            var data = Resources.LoadAsync<TextAsset>(StoryDialogueDatabase.Resource);
            foreach (var request in frames) yield return request;
            yield return music;
            yield return data;

            Assets assets;
            try
            {
                if (!(data.asset is TextAsset dialogue))
                    throw new InvalidOperationException("Missing SC-03 dialogue data.");
                assets = new Assets { Lines = StoryDialogueDatabase.Read(dialogue.text) };
                assets.Music = music.asset as AudioClip;
                CopyTextures(frames, Frames, assets.Frames);
            }
            catch (Exception error)
            {
                failed(error);
                yield break;
            }
            ready(assets);
        }

        public IEnumerator Play(RectTransform stage, Assets assets, Func<float, float, IEnumerator> curtain)
        {
            var backdrop = Ui.Rect("Morning", stage, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<RawImage>();
            backdrop.texture = assets.Frames[0];
            backdrop.raycastTarget = false;
            if (assets.Music && GameSettings.MusicEnabled)
            {
                Sound.SetMusic(false, 0);
                _score = stage.gameObject.AddComponent<AudioSource>();
                _score.clip = assets.Music;
                _score.loop = true;
                _score.volume = GameSettings.MusicVolume / 100f;
                _score.Play();
            }
            var subtitles = Ui.Rect("Subtitles", stage, 0, 740, 1920, 340);
            var group = subtitles.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            var shade = Ui.Panel("Dusk", subtitles, EffectSprites.Shade, new Color32(14, 11, 12, 236),
                790, -790, 340, 1920);
            shade.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var name = Ui.Text("Speaker", subtitles, "", 36, 210, 105, 1500, 52, new Color32(242, 194, 123, 255));
            var words = Ui.Text("Line", subtitles, "", 42, 260, 160, 1400, 115, LinenKit.Cream);
            words.richText = false;
            Ui.Panel("Stitch", subtitles, null, Ui.Gold, 954, 295, 12, 12).transform.localRotation = Quaternion.Euler(0, 0, 45);
            var skip = false;
            var button = Ui.Panel("Skip", stage, null, new Color(0,0,0,.4f), 1660, 36, 218, 58, true);
            Ui.Text("Caption", button.transform, CardLocalization.Text("Пропустить","Прапусціць","Pomiń","Skip"),
                25, 0, 0, 218, 58, LinenKit.Cream);
            button.gameObject.AddComponent<Button>().onClick.AddListener(() => skip = true);
            Frame(0);
            yield return curtain(0, FadeIn);
            yield return Wait(_openingSeconds);
            Frame(1);
            yield return Wait(1.3f);
            var id = StoryDialogueDatabase.First;
            while (!skip && !string.IsNullOrEmpty(id))
            {
                var line = assets.Lines[id];
                if (line.frameId == StoryDialogueDatabase.GateFrame)
                {
                    Frame(2);
                    yield return Wait(.8f);
                }
                name.text = line.Speaker;
                words.text = line.Text;
                float age = 0;
                float duration = Mathf.Max(3, words.text.Length / 13f + 1);
                while (!skip && age < duration)
                {
                    group.alpha = Mathf.Clamp01(age / .25f);
                    if (ConsumePress() && age > .18f) break;
                    age += Time.unscaledDeltaTime;
                    yield return null;
                }
                for (float t = 0; t < .16f && !skip; t += Time.unscaledDeltaTime)
                {
                    group.alpha = 1 - t / .16f;
                    yield return null;
                }
                group.alpha = 0;
                id = line.next;
            }
            if (!skip)
            {
                Frame(3);
                for (float t = 0; t < 6.8f && !skip; t += Time.unscaledDeltaTime)
                {
                    if (_score) _score.volume = GameSettings.MusicVolume / 100f * Mathf.Clamp01(6.8f - t);
                    yield return null;
                }
            }
            yield return curtain(1, FadeOut);

            Rect Cell(int i) => new Rect(i % 2 * .5f + .003f, i < 2 ? .503f : .003f, .494f, .494f);
            void Frame(int i) => backdrop.uvRect = Cell(i);
            IEnumerator Wait(float seconds)
            {
                for (float t = 0; t < seconds && !skip; t += Time.unscaledDeltaTime)
                {
                    if (ConsumePress()) break;
                    yield return null;
                }
            }
        }

        private static void CopyTextures(ResourceRequest[] requests, string[] names, Texture2D[] destination)
        {
            for (int i = 0; i < requests.Length; i++)
            {
                destination[i] = requests[i].asset as Texture2D;
                if (destination[i] == null)
                    throw new InvalidOperationException("Missing SC-03 texture: " + names[i]);
            }
        }
    }
}
