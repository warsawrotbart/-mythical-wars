using System;
using UnityEngine;

namespace MythicalWars.Game
{
    // Stops the game time while it is open.
    internal sealed class PauseMenu : MonoBehaviour
    {
        private const float ButtonX = 710;
        private const float ButtonWidth = 500;

        public static PauseMenu Open(RectTransform stage, BattleArt art, Action onRestart, Action onExit, BattleExit exit)
        {
            var shade = Ui.Panel("Pause", stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            var menu = shade.gameObject.AddComponent<PauseMenu>();
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, art["Board/panel"], 640, 80, 640, 920);
            Ui.Title("Title", window, "Пауза", 84, 640, 106, 640, 110);
            Ui.Line(window, 700, 222, 520);
            Ui.Button("Resume", window, art["Board/panel"], Ui.Chosen, "Продолжить", 42, ButtonX, 260, ButtonWidth, 96, menu.Close);
            SettingsPanel.Create(window, art, ButtonX, 390, ButtonWidth);
            Ui.Button("Restart", window, art["Board/panel"], Ui.Dark, "Начать заново", 40, ButtonX, 750, ButtonWidth, 96, onRestart);
            Ui.Button("Exit", window, art["Board/panel"], Ui.Dark, BattleExits.PauseLabel(exit), 40, ButtonX, 866, ButtonWidth, 96, onExit);
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
            GameSettings.Paused = true;
            Sound.Play(Sfx.Open);
            return menu;
        }

        public void Close()
        {
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            GameSettings.Paused = false;
        }
    }
}
