using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed class CardFrameImage : Image
    {
        private const int SegmentsPerSide = 32;
        private const int Segments = 4 * SegmentsPerSide;
        private static readonly Vector2 FrameSize = new Vector2(1024, 1536);
        private static readonly Rect SourceOpening = new Rect(158, 147, 700, 900);
        private static readonly Rect FixedBorder = Rect.MinMaxRect(68, 82, 956, 1450);

        private Rect _opening;
        private float _cornerRadius;

        public void SetOpening(Rect opening, float cornerRadius = 0)
        {
            if (_opening == opening && Mathf.Approximately(_cornerRadius, cornerRadius))
                return;
            _opening = opening;
            _cornerRadius = cornerRadius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (sprite == null || _opening.width <= 0)
            {
                base.OnPopulateMesh(mesh);
                return;
            }

            // Reshape the creature frame's inner rim without moving its outer edge.
            var bounds = GetPixelAdjustedRect();
            var uv = DataUtility.GetOuterUV(sprite);
            mesh.Clear();
            for (var index = 0; index < Segments; index++)
            {
                var outside = PerimeterPoint(index);
                var direction = ((outside - SourceOpening.center) / (SourceOpening.size * .5f)).normalized;
                var source = direction * (SourceOpening.size * .5f);
                var target = OpeningEdge(direction);
                var fixedEdge = FixedEdge(outside);
                AddVertex(mesh, bounds, uv, outside, outside);
                AddVertex(mesh, bounds, uv, fixedEdge, fixedEdge);
                AddVertex(mesh, bounds, uv, SourceOpening.center + source, _opening.center + target);
                // Keep the rim's antialiased edge through to the transparent interior.
                AddVertex(mesh, bounds, uv, SourceOpening.center + source * .94f, _opening.center + target * .94f);
            }

            for (var index = 0; index < Segments; index++)
            {
                var first = index * 4;
                var next = ((index + 1) % Segments) * 4;
                for (var ring = 0; ring < 3; ring++)
                {
                    mesh.AddTriangle(first + ring, next + ring, next + ring + 1);
                    mesh.AddTriangle(next + ring + 1, first + ring + 1, first + ring);
                }
            }
        }

        private Vector2 OpeningEdge(Vector2 direction)
        {
            var half = _opening.size * .5f;
            var ray = direction * half;
            var positiveRay = new Vector2(Mathf.Abs(ray.x), Mathf.Abs(ray.y));
            var scale = Mathf.Min(half.x / positiveRay.x, half.y / positiveRay.y);
            var corner = half - Vector2.one * _cornerRadius;
            var straightEdge = positiveRay * scale;
            if (straightEdge.x <= corner.x || straightEdge.y <= corner.y)
                return ray * scale;

            // Intersect the ray with the rounded corner. For a circle the corner center is the origin.
            var a = positiveRay.sqrMagnitude;
            var b = Vector2.Dot(positiveRay, corner);
            var c = corner.sqrMagnitude - _cornerRadius * _cornerRadius;
            return ray * ((b + Mathf.Sqrt(Mathf.Max(0, b * b - a * c))) / a);
        }

        private static Vector2 FixedEdge(Vector2 outside)
        {
            var center = SourceOpening.center;
            var ray = outside - center;
            var wallX = ray.x < 0 ? FixedBorder.xMin : FixedBorder.xMax;
            var wallY = ray.y < 0 ? FixedBorder.yMin : FixedBorder.yMax;
            var scale = Mathf.Min((wallX - center.x) / ray.x, (wallY - center.y) / ray.y);
            return center + ray * scale;
        }

        private static Vector2 PerimeterPoint(int index)
        {
            var along = index % SegmentsPerSide / (float)SegmentsPerSide;
            return (index / SegmentsPerSide) switch
            {
                0 => new Vector2(along * FrameSize.x, 0),
                1 => new Vector2(FrameSize.x, along * FrameSize.y),
                2 => new Vector2((1 - along) * FrameSize.x, FrameSize.y),
                _ => new Vector2(0, (1 - along) * FrameSize.y)
            };
        }

        private void AddVertex(VertexHelper mesh, Rect bounds, Vector4 uv, Vector2 source, Vector2 target)
        {
            var position = target / FrameSize;
            var sample = source / FrameSize;
            mesh.AddVert(new Vector3(bounds.xMin + position.x * bounds.width, bounds.yMax - position.y * bounds.height), color,
                new Vector2(Mathf.Lerp(uv.x, uv.z, sample.x), Mathf.Lerp(uv.w, uv.y, sample.y)));
        }
    }
}
