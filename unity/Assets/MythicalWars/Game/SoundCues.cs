namespace MythicalWars.Game
{
    internal enum Sfx
    {
        Hover, Click, Denied, Open, CardPlay, CardDraw, CardBurn, Spell, Weapon, HeroPower, Attack, Summon,
        HitLight, HitHeavy, HitCrushing, Death, Heal, Buff, Rebirth, TurnMine, TurnEnemy, Dawn, Dusk, Victory, Defeat,
    }

    // Buttons and windows sound on the pause; the battle stops with it.
    internal enum SoundChannel
    {
        Ui,
        Battle,
    }

    internal readonly struct SoundCue
    {
        public readonly string Group;
        public readonly SoundChannel Channel;
        public readonly float Volume, Pitch, MinInterval;

        public SoundCue(string group, SoundChannel channel, float volume, float pitch, float minInterval)
        {
            Group = group;
            Channel = channel;
            Volume = volume;
            Pitch = pitch;
            MinInterval = minInterval;
        }
    }

    // Which clips each sound plays, how loud and how often; the volume steps of the settings.
    internal static class SoundCues
    {
        public static readonly int[] VolumeSteps = { 100, 70, 40, 0 };

        private static readonly SoundCue[] Cues =
        {
            Ui("Hover", .35f, 1, .06f),
            Ui("Click", .6f, 1, .05f),
            Ui("Denied", .6f, 1, .2f),
            Ui("Open", .6f, 1, .1f),
            Battle("CardPlay", .9f, 1, .05f),
            Battle("CardDraw", .7f, 1, .05f),
            Battle("CardBurn", .8f, 1, .05f),
            Battle("Spell", .8f, 1, .05f),
            Battle("Weapon", .9f, 1, .05f),
            Battle("HeroPower", .7f, 1, .1f),
            Battle("Attack", .8f, 1, .05f),
            Battle("Summon", .9f, 1, .05f),
            Battle("HitLight", .8f, 1, .05f),
            Battle("HitHeavy", 1, 1, .05f),
            Battle("HitCrushing", 1, 1, .05f),
            Battle("Death", .9f, 1, .05f),
            Battle("Heal", .7f, 1, .09f),
            Battle("Buff", .7f, 1, .09f),
            Battle("Heal", .8f, .85f, .1f),
            Battle("Turn", .8f, 1, .2f),
            Battle("Turn", .8f, .88f, .2f),
            Battle("DayNight", .7f, 1, .5f),
            Battle("DayNight", .7f, .8f, .5f),
            Battle("Victory", 1, 1, 1),
            Battle("Defeat", 1, 1, 1),
        };

        public static SoundCue Of(Sfx sfx)
        {
            return Cues[(int)sfx];
        }

        // The strongest damage of one moment: one blow for the whole group.
        public static Sfx Hit(int strongest)
        {
            return strongest <= 2 ? Sfx.HitLight : strongest <= 5 ? Sfx.HitHeavy : Sfx.HitCrushing;
        }

        public static int NextVolume(int volume)
        {
            foreach (var step in VolumeSteps)
                if (step < volume)
                    return step;
            return VolumeSteps[0];
        }

        public static string VolumeLabel(int volume)
        {
            return volume == 0 ? "Звук: выкл" : "Звук: " + volume + "%";
        }

        private static SoundCue Ui(string group, float volume, float pitch, float minInterval)
        {
            return new SoundCue(group, SoundChannel.Ui, volume, pitch, minInterval);
        }

        private static SoundCue Battle(string group, float volume, float pitch, float minInterval)
        {
            return new SoundCue(group, SoundChannel.Battle, volume, pitch, minInterval);
        }
    }
}
