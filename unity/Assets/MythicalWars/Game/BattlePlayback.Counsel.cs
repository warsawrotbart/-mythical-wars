using System.Collections;
using System.Linq;
using MythicalWars.Engine.Battle;
using UnityEngine;

namespace MythicalWars.Game
{
    internal sealed partial class BattlePlayback
    {
        private IEnumerator Counsel(BattleStep draw)
        {
            var owner = draw.Owner;
            var timing = BattleAnimationSettings.Current;
            var center = new Vector2(960, -455);
            var fan = new CardView[7];
            // Use public card backs for the opponent. No deck order or hidden identity is read.
            int chosen = 3;
            for (int i = 0; i < fan.Length; i++)
            {
                var id = owner == Me ? "TKN-0" + (25 + i) : null;
                fan[i] = CreateCard(id, center, owner != Me, owner);
                if (id != null && id == draw.CardId)
                {
                    chosen = i;
                    fan[i].Show(draw.After.Sides[owner].Hand.FirstOrDefault(c => c.Uid == draw.Uid));
                }
            }
            Vector2 Spread(int i) => center + new Vector2((i - 3) * 186, -11 * (i - 3) * (i - 3));
            var selected = fan[chosen];
            selected.transform.SetAsLastSibling();
            Sound.Play(Sfx.CardDraw);
            var open = timing.counselSpread;
            for (float time = 0; time < open; time += Time.deltaTime)
            {
                var t = Mathf.SmoothStep(0, 1, time / open);
                for (int i = 0; i < fan.Length; i++)
                {
                    var r = fan[i].Rect;
                    r.anchoredPosition = Vector2.Lerp(center, Spread(i), t);
                    r.localScale = Vector3.one * Mathf.Lerp(.25f, i == chosen ? 1.24f : 1f, t);
                    r.localRotation = Quaternion.Euler(0, 0, (3 - i) * 6 * t);
                }
                yield return null;
            }
            _effects.Ring(Spread(chosen), Ui.Gold, 380);
            _effects.Glint(Spread(chosen), Ui.Gold, 310);
            yield return ReadOpponentCard(timing.counselHold);
            var hand = _table.HandCenter(owner) + (owner == Me ? Vector2.right * 220 : Vector2.zero);
            var deck = (_field?.DeckAt(owner) ?? BattleTable.Deck(owner));
            Sound.Play(Sfx.CardPlay);
            for (float time = 0; time < open + .24f; time += Time.deltaTime)
            {
                for (int i = 0; i < fan.Length; i++)
                {
                    var t = Mathf.SmoothStep(0, 1, (time - .04f * i) / open);
                    var r = fan[i].Rect;
                    r.anchoredPosition = Vector2.Lerp(Spread(i), i == chosen ? hand : deck, t)
                        + Vector2.up * (65 * Mathf.Sin(Mathf.PI * t));
                    r.localRotation = Quaternion.Euler(0, 0, (3 - i) * 6 * (1 - t));
                    r.localScale = Vector3.one * (i == chosen ? Mathf.Lerp(1.24f, .85f, t) : 1 - t);
                }
                yield return null;
            }
            foreach (var card in fan) UnityEngine.Object.Destroy(card.gameObject);
            _effects.Ring(deck, Ui.Gold, 195);
            if (owner == Me) _table.Arrive(draw.Uid, hand);
            Apply(draw);
        }
    }
}
