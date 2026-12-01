using System;
using TMPro;
using UnityEngine;

namespace MythicalWars.Game
{
    // Stops the game time while it is open.
    internal sealed class PauseMenu : MonoBehaviour
    {
        private const float ButtonX = 710;
        private const float ButtonWidth = 500;

        public static PauseMenu Open(RectTransform stage, BattleArt art, Action onRestart, Action onExit, BattleExit exit, Action refreshBattle)
        {
            var shade = Ui.Panel("Pause", stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            var menu = shade.gameObject.AddComponent<PauseMenu>();
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, art["Board/panel"], 640, 80, 640, 920);
            string Title() => CardLocalization.Text("Пауза", "Паўза", "Pauza", "Paused");
            string Resume() => CardLocalization.Text("Продолжить", "Працягнуць", "Wznów", "Resume");
            string Restart() => CardLocalization.Text("Начать заново", "Пачаць спачатку", "Zacznij od nowa", "Restart");
            // The way back to the map has no translations yet.
            string Exit() => exit == BattleExit.Menu
                ? CardLocalization.Text("Выйти в меню", "Выйсці ў меню", "Wróć do menu", "Exit to menu")
                : BattleExits.PauseLabel(exit);

            var title = Ui.Title("Title", window, Title(), 72, 640, 94, 640, 94);
            Ui.Line(window, 700, 184, 520);
            var resume = Ui.Button("Resume", window, art["Board/panel"], Ui.Chosen, Resume(), 42, ButtonX, 204, ButtonWidth, 96, menu.Close)
                .GetComponentInChildren<TextMeshProUGUI>();
            var restart = Ui.Button("Restart", window, art["Board/panel"], Ui.Dark, Restart(), 40, ButtonX, 786, ButtonWidth, 96, onRestart)
                .GetComponentInChildren<TextMeshProUGUI>();
            var leave = Ui.Button("Exit", window, art["Board/panel"], Ui.Dark, Exit(), 40, ButtonX, 894, ButtonWidth, 96, onExit)
                .GetComponentInChildren<TextMeshProUGUI>();
            SettingsPanel.Create(window, art, ButtonX, 310, ButtonWidth, () =>
            {
                title.text = Title();
                resume.text = Resume();
                restart.text = Restart();
                leave.text = Exit();
                refreshBattle();
            });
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
