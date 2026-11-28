using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // All sparks in one mesh: a particle system is not visible on an overlay canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SparkLayer : MaskableGraphic
    {
        private const int Limit = 600;

        private readonly List<Spark> _sparks = new List<Spark>();

        public override Texture mainTexture => EffectSprites.Dot.texture;

        public static SparkLayer Create(Transform parent)
        {
            var layer = Ui.Rect("Sparks", parent, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<SparkLayer>();
            layer.raycastTarget = false;
            return layer;
        }

        // Positions are anchored positions of the stage, the origin is at its top left.
        public void Add(Vector2 at, Vector2 velocity, float size, float life, Color tint, float gravity = 0)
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
                Gravity = gravity
            });
        }

        private void Update()
        {
            if (_sparks.Count == 0)
                return;
            var delta = Time.deltaTime;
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
                var half = spark.Size * (.35f + .65f * share) / 2;
                Color32 tint = new Color(spark.Tint.r, spark.Tint.g, spark.Tint.b, spark.Tint.a * Mathf.Min(1, share * 2));
                var first = mesh.currentVertCount;
                mesh.AddVert(spark.Position + new Vector2(-half, -half), tint, new Vector4(0, 0));
                mesh.AddVert(spark.Position + new Vector2(-half, half), tint, new Vector4(0, 1));
                mesh.AddVert(spark.Position + new Vector2(half, half), tint, new Vector4(1, 1));
                mesh.AddVert(spark.Position + new Vector2(half, -half), tint, new Vector4(1, 0));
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
        }
    }
}
