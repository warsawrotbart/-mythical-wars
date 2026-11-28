using System;
using UnityEngine;

namespace MythicalWars.Game
{
    // Stops the game time while it is open.
    internal sealed class PauseMenu : MonoBehaviour
    {
        private const float ButtonX = 710;
        private const float ButtonWidth = 500;

        public static PauseMenu Open(RectTransform stage, BattleArt art, Action onRestart, Action onMenu)
        {
            var shade = Ui.Panel("Pause", stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            var menu = shade.gameObject.AddComponent<PauseMenu>();
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, art["Board/panel"], 640, 130, 640, 820);
            Ui.Title("Title", window, "Пауза", 84, 640, 156, 640, 110);
            Ui.Line(window, 700, 272, 520);
            Ui.Button("Resume", window, art["Board/panel"], Ui.Chosen, "Продолжить", 42, ButtonX, 310, ButtonWidth, 96, menu.Close);
            SettingsPanel.Create(window, art, ButtonX, 440, ButtonWidth);
            Ui.Button("Restart", window, art["Board/panel"], Ui.Dark, "Начать заново", 40, ButtonX, 690, ButtonWidth, 96, onRestart);
            Ui.Button("Menu", window, art["Board/panel"], Ui.Dark, "Выйти в меню", 40, ButtonX, 806, ButtonWidth, 96, onMenu);
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
            GameSettings.Paused = true;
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
