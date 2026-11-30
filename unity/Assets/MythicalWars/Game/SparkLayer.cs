using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // All sparks in one mesh. A layer of light adds to the picture, a layer of smoke covers it.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SparkLayer : MaskableGraphic
    {
        private const int Limit = 900;

        private readonly List<Spark> _sparks = new List<Spark>();
        private Texture _texture;
        private bool _unscaled;

        public override Texture mainTexture => _texture;

        // Unscaled sparks belong to the interface: the pace of the battle and the pause do not change them.
        public static SparkLayer Create(Transform parent, bool smoke = false, bool unscaled = false)
        {
            var layer = Ui.Rect(smoke ? "Smoke" : "Sparks", parent, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<SparkLayer>();
            layer.raycastTarget = false;
            layer._texture = (smoke ? EffectSprites.Smoke : EffectSprites.Dot).texture;
            layer._unscaled = unscaled;
            if (!smoke)
                layer.Lit(true);
            return layer;
        }

        // Positions are anchored positions of the stage, the origin is at its top left.
        // Stretch draws a spark as a streak along its way, growth swells a puff of smoke, blink makes a firefly.
        public void Add(Vector2 at, Vector2 velocity, float size, float life, Color tint, float gravity = 0, float stretch = 0, float growth = 0,
            float blink = 0)
        {
            if (GameSettings.ReducedMotion || _sparks.Count >= Limit)
                return;
            _sparks.Add(new Spark
            {
                Position = at + new Vector2(-Ui.Width / 2, Ui.Height / 2),
                Velocity = velocity,
                Size = size,
                Life = life,
                Left = life,
                Tint = tint,
                Gravity = gravity,
                Stretch = stretch,
                Growth = growth,
                Blink = blink,
                Turn = Random.Range(0f, Mathf.PI * 2)
            });
        }

        private void Update()
        {
            if (_sparks.Count == 0)
                return;
            var delta = _unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            for (var i = _sparks.Count - 1; i >= 0; i--)
            {
                var spark = _sparks[i];
                spark.Left -= delta;
                if (spark.Left <= 0)
                {
                    _sparks[i] = _sparks[_sparks.Count - 1];
                    _sparks.RemoveAt(_sparks.Count - 1);
                    continue;
                }
                spark.Velocity.y -= spark.Gravity * delta;
                spark.Velocity *= Mathf.Exp(-1.6f * delta);
                spark.Position += spark.Velocity * delta;
                _sparks[i] = spark;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var spark in _sparks)
            {
                var share = spark.Left / spark.Life;
                var alpha = spark.Tint.a * Mathf.Min(1, share * 2) * Mathf.Min(1, (1 - share) * 12);
                if (spark.Blink > 0)
                    alpha *= .35f + .65f * Mathf.Abs(Mathf.Sin(spark.Turn + spark.Left * spark.Blink));
                Color32 tint = new Color(spark.Tint.r, spark.Tint.g, spark.Tint.b, alpha);
                var half = spark.Size * (spark.Growth > 0 ? 1 + spark.Growth * (1 - share) : .35f + .65f * share) / 2;
                var speed = spark.Velocity.magnitude;
                Vector2 along;
                var length = half;
                if (spark.Stretch > 0 && speed > 1)
                {
                    along = spark.Velocity / speed;
                    length += speed * spark.Stretch;
                }
                else
                    along = spark.Growth > 0 ? new Vector2(Mathf.Cos(spark.Turn), Mathf.Sin(spark.Turn)) : Vector2.right;
                var forward = along * length;
                var side = new Vector2(-along.y, along.x) * half;
                var first = mesh.currentVertCount;
                mesh.AddVert(spark.Position - forward - side, tint, new Vector4(0, 0));
                mesh.AddVert(spark.Position - forward + side, tint, new Vector4(0, 1));
                mesh.AddVert(spark.Position + forward + side, tint, new Vector4(1, 1));
                mesh.AddVert(spark.Position + forward - side, tint, new Vector4(1, 0));
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }

        private struct Spark
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Size;
            public float Life;
            public float Left;
            public Color Tint;
            public float Gravity;
            public float Stretch;
            public float Growth;
            public float Blink;
            public float Turn;
        }
    }
}
