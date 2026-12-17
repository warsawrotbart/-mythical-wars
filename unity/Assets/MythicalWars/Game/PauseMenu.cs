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

        private GameObject _confirmation;

        public static PauseMenu Open(RectTransform stage, BattleArt art, Action onRestart, Action onMenu, Action onSurrender, Action refreshBattle)
        {
            var shade = Ui.Panel("Pause", stage, null, new Color(0, 0, 0, .72f), 0, 0, Ui.Width, Ui.Height, true);
            var menu = shade.gameObject.AddComponent<PauseMenu>();
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Window("Panel", window, art["Board/panel"], 640, 80, 640, 920);
            string Title() => CardLocalization.Text("Пауза", "Паўза", "Pauza", "Paused");
            string Resume() => CardLocalization.Text("Продолжить", "Працягнуць", "Wznów", "Resume");
            string Restart() => CardLocalization.Text("Начать заново", "Пачаць спачатку", "Zacznij od nowa", "Restart");
            string Exit() => CardLocalization.Text("Выйти в меню", "Выйсці ў меню", "Wróć do menu", "Exit to menu");

            string Surrender() => CardLocalization.Text("Сдаться", "Здацца", "Poddaj się", "Surrender");

            var title = Ui.Title("Title", window, Title(), 72, 640, 94, 640, 94);
            Ui.Line(window, 700, 184, 520);
            var resume = Ui.Button("Resume", window, art["Board/panel"], Ui.Chosen, Resume(), 42, ButtonX, 204, ButtonWidth, 96, menu.Close)
                .GetComponentInChildren<TextMeshProUGUI>();
            var surrender = Ui.Button("Surrender", window, art["Board/panel"], Ui.Dark, Surrender(), 36,
                ButtonX, 768, ButtonWidth, 68, () =>
                {
                    if (menu._confirmation != null)
                        return;
                    menu._confirmation = MainMenu.Confirm((RectTransform)shade.transform, art, CardLocalization.Text(
                        "Сдаться и завершить бой?", "Здацца і скончыць бой?",
                        "Poddać się i zakończyć walkę?", "Surrender and end the match?"), Surrender(), onSurrender);
                }).GetComponentInChildren<TextMeshProUGUI>();
            var restart = Ui.Button("Restart", window, art["Board/panel"], Ui.Dark, Restart(), 36, ButtonX, 844, ButtonWidth, 68, onRestart)
                .GetComponentInChildren<TextMeshProUGUI>();
            var exit = Ui.Button("Menu", window, art["Board/panel"], Ui.Dark, Exit(), 36, ButtonX, 920, ButtonWidth, 68, onMenu)
                .GetComponentInChildren<TextMeshProUGUI>();
            SettingsPanel.Create(window, art, ButtonX, 310, ButtonWidth, () =>
            {
                title.text = Title();
                resume.text = Resume();
                surrender.text = Surrender();
                restart.text = Restart();
                exit.text = Exit();
                refreshBattle();
            });
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
            GameSettings.Paused = true;
            Sound.Play(Sfx.Open);
            return menu;
        }

        public void Close()
        {
            if (_confirmation != null)
                Destroy(_confirmation);
            else
                Destroy(gameObject);
        }

        private void OnDestroy()
        {
            GameSettings.Paused = false;
        }
    }
}
