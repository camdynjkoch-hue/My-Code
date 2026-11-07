using BlackWall.Util;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// A pooled LineRenderer plus a managed copy of its state, so unchanged values never cost an IL2CPP call.
    /// Every lightning bolt, spark, ring and glitch bar in the mod is one of these.
    /// </summary>
    internal sealed class FxLine
    {
        public readonly LineRenderer Renderer;
        public readonly Vector3[] Points;

        private int _count = -1;
        private bool _visible;
        private float _startWidth = -1f;
        private float _endWidth = -1f;
        private Color _startColor;
        private Color _endColor;
        private bool _colorSet;
        private bool _loop;

        public FxLine(string name, FxMat material, int maxPoints)
        {
            GameObject go = FxRoot.CreateChild(name);
            Renderer = go.AddComponent<LineRenderer>();
            Renderer.useWorldSpace = true;
            Renderer.sharedMaterial = FxMaterials.Get(material);
            Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer.receiveShadows = false;
            Renderer.alignment = LineAlignment.View;
            Renderer.numCapVertices = 0;
            Renderer.numCornerVertices = 0;
            Renderer.enabled = false;

            Points = new Vector3[maxPoints];
        }

        public bool Visible => _visible;

        public void SetVisible(bool visible)
        {
            if (_visible == visible)
                return;

            _visible = visible;
            Renderer.enabled = visible;
        }

        public void SetLoop(bool loop)
        {
            if (_loop == loop)
                return;

            _loop = loop;
            Renderer.loop = loop;
        }

        public void SetWidth(float start, float end)
        {
            if (Diff(start, _startWidth))
            {
                _startWidth = start;
                Renderer.startWidth = start;
            }

            if (Diff(end, _endWidth))
            {
                _endWidth = end;
                Renderer.endWidth = end;
            }
        }

        public void SetWidth(float width) => SetWidth(width, width);

        public void SetColor(Color start, Color end)
        {
            if (!_colorSet || Diff(start, _startColor))
            {
                _startColor = start;
                Renderer.startColor = start;
            }

            if (!_colorSet || Diff(end, _endColor))
            {
                _endColor = end;
                Renderer.endColor = end;
            }

            _colorSet = true;
        }

        public void SetAlpha(float alpha) => SetColor(Col.Make(1f, 1f, 1f, alpha), Col.Make(1f, 1f, 1f, alpha));

        /// <summary>Uploads <see cref="Points"/>[0..count) to the renderer.</summary>
        public void Commit(int count)
        {
            if (count != _count)
            {
                _count = count;
                Renderer.positionCount = count;
            }

            for (int i = 0; i < count; i++)
                Renderer.SetPosition(i, Points[i]);
        }

        private static bool Diff(float a, float b) => a - b > 0.0005f || b - a > 0.0005f;

        private static bool Diff(Color a, Color b) => Diff(a.r, b.r) || Diff(a.g, b.g) || Diff(a.b, b.b) || Diff(a.a, b.a);
    }
}
