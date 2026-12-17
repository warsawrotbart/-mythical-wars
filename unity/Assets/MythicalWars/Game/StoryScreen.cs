using System;
using PrimeTween;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class StoryScreen
    {
        public static void Show(RectTransform stage, BattleArt art, bool hasRoute, Action<string> startNew, Action resume, Func<bool> reset, Action exitToMenu = null)
        {
            var screen = Ui.Rect("Story", stage, 0, 0, Ui.Width, Ui.Height);
            Ui.Panel("Background", screen, art["Board/field_day"], Color.white, 0, 0, Ui.Width, Ui.Height);
            Ui.Panel("Shade", screen, null, new Color(.04f, .05f, .04f, .77f), 0, 0, Ui.Width, Ui.Height, true);

            var selection = Ui.Rect("ScenarioSelection", screen, 0, 0, Ui.Width, Ui.Height);
            var group = selection.gameObject.AddComponent<CanvasGroup>();
            if (!GameSettings.ReducedMotion)
            {
                group.alpha = 0;
                Tween.Alpha(group, 1, .24f, Ease.OutQuad, useUnscaledTime: true);
            }

            var launched = false;
            void Back()
            {
                if (launched)
                    return;
                screen.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(screen.gameObject);
                exitToMenu?.Invoke();
            }

            EscapeClose.Add(screen.gameObject, Back);
            StorySelection.Build(selection, hasRoute, Back, id =>
            {
                if (launched || id != "Warrior")
                    return;
                launched = true;
                group.interactable = false;
                if (hasRoute)
                    resume();
                else
                    startNew(id);
            }, ConfirmRestart);

            void ConfirmRestart(string id)
            {
                if (launched || !group.interactable || id != "Warrior" || !hasRoute)
                    return;

                group.interactable = false;
                var modal = Ui.Panel("ConfirmRestart", screen, null, new Color(0, 0, 0, .7f),
                    0, 0, Ui.Width, Ui.Height, true);
                var panel = Ui.Panel("ConfirmRestartPanel", modal.transform, art["Board/panel"], Ui.Dark,
                    510, 350, 900, 380, true);
                Ui.Text("Title", panel.transform, CardLocalization.Text(
                    "Начать кампанию заново?", "Пачаць кампанію нанова?",
                    "Zacząć kampanię od nowa?", "Restart the campaign?"), 42, 42, 28, 816, 74);
                var message = Ui.Text("Message", panel.transform, CardLocalization.Text(
                    "Весь прогресс этой кампании будет сброшен. Новую игру можно начать на экране выбора истории.",
                    "Увесь прагрэс гэтай кампаніі будзе скінуты. Новую гульню можна пачаць на экране выбару гісторыі.",
                    "Cały postęp tej kampanii zostanie zresetowany. Nową grę możesz rozpocząć na ekranie wyboru historii.",
                    "All progress in this campaign will be reset. You can start a new game from the story selection screen."), 32, 52, 116, 796, 118);

                void Cancel()
                {
                    if (launched)
                        return;
                    modal.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(modal.gameObject);
                    group.interactable = true;
                }

                EscapeClose.Add(modal.gameObject, Cancel);
                Ui.Button("CancelRestart", panel.transform, art["Board/panel"], Ui.Dark,
                    CardLocalization.Text("Отмена", "Скасаваць", "Anuluj", "Cancel"),
                    32, 52, 263, 372, 76, Cancel);
                Ui.Button("Confirm", panel.transform, art["Board/panel"], Ui.Chosen,
                    CardLocalization.Text("Начать заново", "Пачаць нанова", "Zacznij od nowa", "Start over"),
                    32, 476, 263, 372, 76, () =>
                    {
                        if (launched)
                            return;
                        launched = reset();
                        if (!launched)
                        {
                            message.text = CardLocalization.Text(
                                "Не удалось сбросить прогресс. Попробуйте ещё раз.",
                                "Не ўдалося скінуць прагрэс. Паспрабуйце яшчэ раз.",
                                "Nie udało się zresetować postępu. Spróbuj ponownie.",
                                "Could not reset campaign progress. Try again.");
                        }
                    });
            }
        }
    }
}
