using System;
using System.Collections;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset _cardData;
        [SerializeField] private BattleArt _art;
        [SerializeField] private Font _titleFont;
        [SerializeField] private Font _textFont;
        [SerializeField] private Font _fallbackFont;
        [SerializeField] private Shader _glowShader;
        [SerializeField] private Shader _dissolveShader;

        private CardData _data;
        private RectTransform _stage;
        private BattleScreen _battle;
        private Image _curtain;
        private bool _switching;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
            PrimeTweenConfig.SetTweensCapacity(800);
            Fx.Use(_glowShader, _dissolveShader);
            Ui.UseFonts(_titleFont, _textFont, _fallbackFont);
            Ui.FrameSprite = _art["Board/frame"];
            _data = CardData.Parse(_cardData.text);
            _stage = CreateStage();
            _curtain = CreateCurtain();
            OpenMenu();
        }

        private void ShowMenu()
        {
            StartCoroutine(Switch(OpenMenu));
        }

        private void ShowDecks()
        {
            StartCoroutine(Switch(() =>
                DeckScreen.Show(_stage, _art, _data, StartBattle, ShowMenu)));
        }

        private void StartBattle(DeckDefinition deck, DeckDefinition enemyDeck)
        {
            StartCoroutine(Switch(() => OpenBattle(deck, enemyDeck)));
        }

        private void OpenMenu()
        {
            MainMenu.Show(_stage, _art, ShowDecks, Quit);
        }

        private void OpenBattle(DeckDefinition deck, DeckDefinition enemyDeck)
        {
            var engine = BattleEngine.Create(_data, deck, enemyDeck, new BattleOptions
            {
                TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { BattleEngine.ApprovedProfile, BattleEngine.ApprovedProfile }
            });
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(engine, _art, () => StartBattle(deck, enemyDeck), ShowMenu);
        }

        // The old screen goes behind the curtain, the new one appears from behind it.
        private IEnumerator Switch(Action open)
        {
            if (_switching)
                yield break;
            _switching = true;
            _curtain.raycastTarget = true;
            yield return Draw(1, .2f);
            ClearStage();
            yield return null;
            open();
            _curtain.raycastTarget = false;
            _switching = false;
            yield return Draw(0, .35f);
        }

        private IEnumerator Draw(float alpha, float duration)
        {
            var start = _curtain.color.a;
            for (var time = 0f; time < duration && (!_switching || alpha > 0); time += Time.unscaledDeltaTime)
            {
                _curtain.color = new Color(0, 0, 0, Mathf.Lerp(start, alpha, time / duration));
                yield return null;
            }
            if (!_switching || alpha > 0)
                _curtain.color = new Color(0, 0, 0, alpha);
        }

        private void ClearStage()
        {
            if (_battle != null)
                DestroyImmediate(_battle);
            GameSettings.Paused = false;
            Tween.StopAll();
            Ui.Clear(_stage);
        }

        private Image CreateCurtain()
        {
            var curtain = new GameObject("Curtain", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            curtain.transform.SetParent(_stage.parent, false);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            curtain.rectTransform.sizeDelta = Vector2.zero;
            curtain.color = Color.clear;
            curtain.raycastTarget = false;
            return curtain;
        }

        private static RectTransform CreateStage()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            // The camera of the scene draws the canvas: its post-processing spreads the light of the effects.
            var view = canvas.GetComponent<Canvas>();
            view.renderMode = RenderMode.ScreenSpaceCamera;
            view.worldCamera = Camera.main;
            view.planeDistance = 10;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Ui.Width, Ui.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform), typeof(RectMask2D)).transform;
            stage.SetParent(canvas.transform, false);
            stage.sizeDelta = new Vector2(Ui.Width, Ui.Height);
            return stage;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
