using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // A ribbon of light behind something that flies; it fades from the tail and removes itself.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class Trail : MaskableGraphic
    {
        private readonly List<Vector2> _points = new List<Vector2>();
        private readonly List<float> _ages = new List<float>();
        private float _width;
        private float _life;
        private float _idle;
        private bool _ended;

        public override Texture mainTexture => EffectSprites.Dot.texture;

        public static Trail Create(Transform parent, Color color, float width, float life)
        {
            var trail = Ui.Rect("Trail", parent, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<Trail>();
            trail.raycastTarget = false;
            trail.color = color;
            trail._width = width;
            trail._life = life;
            trail.Lit(true);
            return trail;
        }

        // An anchored position of the stage.
        public void Add(Vector2 at)
        {
            _points.Add(at + new Vector2(-Ui.Width / 2, Ui.Height / 2));
            _ages.Add(0);
            _idle = 0;
        }

        // No more points: the trail goes out and is destroyed.
        public void End()
        {
            _ended = true;
        }

        private void Update()
        {
            for (var i = 0; i < _ages.Count; i++)
                _ages[i] += Time.deltaTime;
            while (_ages.Count > 0 && _ages[0] >= _life)
            {
                _ages.RemoveAt(0);
                _points.RemoveAt(0);
            }
            // A trail that was left without its end goes out by itself.
            _idle += Time.deltaTime;
            if ((_ended || _idle > _life) && _points.Count < 2)
                Destroy(gameObject);
            else
                SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (var i = 0; i < _points.Count; i++)
            {
                var along = _points[Mathf.Min(i + 1, _points.Count - 1)] - _points[Mathf.Max(i - 1, 0)];
                if (along == Vector2.zero)
                    along = Vector2.right;
                var fresh = 1 - _ages[i] / _life;
                var side = Vector2.Perpendicular(along.normalized) * (_width * (.25f + .75f * fresh) / 2);
                Color32 tint = new Color(color.r, color.g, color.b, color.a * fresh);
                mesh.AddVert(_points[i] - side, tint, new Vector4(.5f, 0));
                mesh.AddVert(_points[i] + side, tint, new Vector4(.5f, 1));
                if (i == 0)
                    continue;
                var first = (i - 1) * 2;
                mesh.AddTriangle(first, first + 1, first + 3);
                mesh.AddTriangle(first + 3, first + 2, first);
            }
        }
    }
}
