using UnityEngine;

namespace MythicalWars.Game
{
    public sealed class BattleAnimationSettings : ScriptableObject
    {
        private static BattleAnimationSettings _current;
        internal static BattleAnimationSettings Current
        {
            get
            {
                if (_current == null)
                    _current = Resources.Load<BattleAnimationSettings>("BattleAnimationSettings");
                if (_current == null)
                    _current = CreateInstance<BattleAnimationSettings>();
                return _current;
            }
        }

        [Header("Темп боя · секунды")]
        [Range(0, 2)] public float botPause = .3f;
        [Header("Добор и розыгрыш · секунды")]
        [Range(.06f, 2)] public float drawReveal = 0.28f;
        [Range(.06f, 2)] public float drawHold = 0.12f;
        [Range(.06f, 2)] public float drawTravel = 0.19f;
        [Range(.06f, 2)] public float playTravel = 0.34f;
        [Range(.06f, 2)] public float playHold = 0.31f;
        [Range(.5f, 5)] public float opponentReveal = 1.5f;
        [Header("Атаки и попадания")]
        [Range(.06f, 2)] public float attackPrepare = 0.17f;
        [Range(.06f, 2)] public float attackLunge = 0.15f;
        [Range(.06f, 2)] public float attackReturn = 0.26f;
        [Range(.06f, 2)] public float hit = 0.4f;
        [Range(.06f, 2)] public float heal = 0.53f;
        [Range(.06f, 2)] public float buff = 0.43f;
        [Range(.06f, 2)] public float wave = 0.13f;
        [Range(.45f, 2)] public float numbers = 0.95f;
        [Header("Призыв и гибель")]
        [Range(.06f, 2)] public float summon = 0.34f;
        [Range(.06f, 2)] public float death = 0.83f;
        [Range(.05f, .5f)] public float landing = .14f;
        [Range(0, .5f)] public float heroWindup = .12f;
        [Range(0, 1.5f)] public float shakeStrength = .8f;
        [Range(1.5f, 3f)] public float opponentScale = 2.1f;
        [Header("Способности и наставления")]
        [Range(.2f, 1.5f)] public float powerFlight = .52f;
        [Range(.2f, 1.5f)] public float counselSpread = .53f;
        [Range(.5f, 4)] public float counselHold = 1.15f;
        [Header("Установка ловушки")]
        [Range(.1f, 1)] public float lift = .36f;
        [Range(.1f, 2)] public float showBeforeSet = .35f;
        [Range(.1f, 1)] public float turn = .28f;
        [Range(.1f, 1)] public float toSlot = .38f;
        [Range(.05f, .8f)] public float settle = .18f;
        [Header("Раскрытие ловушки")]
        [Range(0, 1)] public float anticipation = .2f;
        [Range(.1f, 1)] public float pulse = .3f;
        [Range(.1f, 1)] public float revealFlight = .4f;
        [Range(.5f, 5)] public float readTime = 1.5f;
        [Range(.1f, 1)] public float fade = .3f;
        [Range(.1f, 1)] public float activation = .6f;
        [Range(0, .8f)] public float dim = .35f;
        [Range(1.5f, 3)] public float cardScale = 2.25f;
    }
}
