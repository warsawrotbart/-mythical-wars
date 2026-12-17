using MythicalWars.Engine.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Materials of light and fire; the shaders come from the scene so that a build keeps them.
    internal static class Fx
    {
        private static readonly int MatteGrayId = Shader.PropertyToID("_MatteGray");
        private static readonly int RogueTintId = Shader.PropertyToID("_RogueTint");
        private static readonly int BronzeId = Shader.PropertyToID("_Bronze");
        private static readonly int FrameReferenceId = Shader.PropertyToID("_FrameReference");
        private static readonly int SilverId = Shader.PropertyToID("_Silver");
        private static readonly int EmbroideryId = Shader.PropertyToID("_Embroidery");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private static Shader _dissolve;

        // Soft light: adds to the picture without blooming much.
        public static Material Glow { get; private set; }

        // Bright light: the bloom spreads it around.
        public static Material Blaze { get; private set; }

        public static Material MatteFrame { get; private set; }
        public static Material SilverDragon { get; private set; }
        public static Material Embroidery { get; private set; }

        private static Material _bronzeFrame;
        private static Material _forestFrame;
        private static Material _sorcererFrame;
        private static Material _rogueFrame;

        internal static readonly Color32 RogueClassColor = new Color32(0x49, 0x35, 0x21, 0xff);

        public static void Use(Shader glow, Shader dissolve)
        {
            _dissolve = dissolve;
            Glow = Light(glow, 1.15f);
            Blaze = Light(glow, 2.4f);
            _bronzeFrame = new Material(dissolve) { hideFlags = HideFlags.DontSave };
            _bronzeFrame.SetFloat(BronzeId, 1);
            MatteFrame = new Material(_bronzeFrame) { hideFlags = HideFlags.DontSave };
            MatteFrame.SetFloat(MatteGrayId, 1);
            _forestFrame = new Material(MatteFrame) { hideFlags = HideFlags.DontSave };
            _forestFrame.SetFloat(MatteGrayId, 2);
            _sorcererFrame = new Material(MatteFrame) { hideFlags = HideFlags.DontSave };
            _sorcererFrame.SetFloat(MatteGrayId, 3);
            _rogueFrame = new Material(MatteFrame) { hideFlags = HideFlags.DontSave };
            _rogueFrame.SetFloat(MatteGrayId, 4);
            _rogueFrame.SetVector(RogueTintId, (Vector4)(Color)RogueClassColor);
            SilverDragon = new Material(dissolve) { hideFlags = HideFlags.DontSave };
            SilverDragon.SetFloat(SilverId, 1);
            Embroidery = new Material(dissolve) { hideFlags = HideFlags.DontSave };
            Embroidery.SetFloat(EmbroideryId, 1);
        }

        private static Material Light(Shader shader, float intensity)
        {
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            material.SetFloat(IntensityId, intensity);
            return material;
        }

        public static T Lit<T>(this T graphic, bool blaze = false) where T : Graphic
        {
            graphic.material = blaze ? Blaze : Glow;
            return graphic;
        }

        // One material for each burning picture: its progress is its own.
        public static Material Burning(Color edge)
        {
            var material = new Material(_dissolve) { hideFlags = HideFlags.DontSave };
            material.SetColor(EdgeColorId, edge);
            material.SetFloat(SeedId, Random.Range(0f, 50f));
            return material;
        }

        public static Material CardFrame(Texture reference, CardClass cardClass)
        {
            var material = cardClass switch
            {
                CardClass.ForestKeeper => _forestFrame,
                CardClass.Sorcerer => _sorcererFrame,
                CardClass.Rogue => _rogueFrame,
                CardClass.Neutral => MatteFrame,
                _ => _bronzeFrame
            };
            if (material.GetTexture(FrameReferenceId) != reference)
                material.SetTexture(FrameReferenceId, reference);
            return material;
        }

        public static Material BurningFinish(Material finish, Material burn)
        {
            var material = new Material(finish) { hideFlags = HideFlags.DontSave };
            material.SetColor(EdgeColorId, burn.GetColor(EdgeColorId));
            material.SetFloat(SeedId, burn.GetFloat(SeedId));
            return material;
        }

        public static void Burn(Material material, float share)
        {
            material.SetFloat(DissolveId, share);
        }
    }
}
