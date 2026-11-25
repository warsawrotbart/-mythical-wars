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
        [SerializeField] private Font _font;

        private CardData _data;
        private RectTransform _stage;
        private BattleScreen _battle;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
            Ui.UseFont(_font);
            _data = CardData.Parse(_cardData.text);
            _stage = CreateStage();
            ShowMenu();
        }

        private void ShowMenu()
        {
            ClearStage();
            MenuScreen.Show(_stage, _art, _data, StartBattle, Quit);
        }

        private void StartBattle(DeckDefinition deck, DeckDefinition enemyDeck)
        {
            ClearStage();
            var engine = BattleEngine.Create(_data, deck, enemyDeck, new BattleOptions
            {
                TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { BattleEngine.ApprovedProfile, BattleEngine.ApprovedProfile }
            });
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(engine, _art, () => StartBattle(deck, enemyDeck), ShowMenu);
        }

        private void ClearStage()
        {
            if (_battle != null)
                DestroyImmediate(_battle);
            Ui.Clear(_stage);
        }

        private static RectTransform CreateStage()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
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
