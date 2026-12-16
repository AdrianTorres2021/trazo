using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>Fondo de hoja cuadriculada con el rayado de las esquinas.</summary>
    public sealed class PaperBackground : VisualElement
    {
        const float GridStep = 20f;

        public PaperBackground()
        {
            AddToClassList("paper");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        void OnGenerate(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 1f || h < 1f)
                return;

            var p = ctx.painter2D;
            p.strokeColor = Palette.PaperLine;
            p.lineWidth = 1f;
            p.lineCap = LineCap.Butt;

            // La cuadrícula se centra para que los márgenes queden simétricos.
            float offsetX = (w % GridStep) * 0.5f;
            p.BeginPath();
            for (float x = offsetX; x <= w; x += GridStep)
            {
                p.MoveTo(new Vector2(x, 0f));
                p.LineTo(new Vector2(x, h));
            }

            for (float y = GridStep * 0.5f; y <= h; y += GridStep)
            {
                p.MoveTo(new Vector2(0f, y));
                p.LineTo(new Vector2(w, y));
            }

            p.Stroke();

            // Rayado diagonal en las esquinas superior derecha e inferior izquierda.
            p.strokeColor = Palette.Graphite.WithAlpha(0.22f);
            p.lineWidth = 1.2f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            for (int i = 0; i < 6; i++)
            {
                // Rayas paralelas "/" cada vez más cortas al alejarse de la esquina.
                float length = 32f - i * 4f;
                Vector2 half = new Vector2(0.36f, -0.5f) * length;
                Vector2 topRight = new Vector2(w - 18f - i * 8f, 24f + i * 1.5f);
                Vector2 bottomLeft = new Vector2(18f + i * 8f, h - 24f - i * 1.5f);
                p.MoveTo(topRight - half);
                p.LineTo(topRight + half);
                p.MoveTo(bottomLeft - half);
                p.LineTo(bottomLeft + half);
            }

            p.Stroke();
        }
    }

    /// <summary>Tres rayitas naranjas que irradian en una dirección.</summary>
    public sealed class Sparks : VisualElement
    {
        readonly float _angle;
        readonly float _spread;
        readonly int _count;

        /// <param name="angle">Dirección central en grados: 0 derecha, 90 abajo, 180 izquierda, -90 arriba.</param>
        public Sparks(float angle, float spread = 70f, int count = 3)
        {
            _angle = angle;
            _spread = spread;
            _count = count;
            AddToClassList("sparks");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        void OnGenerate(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 1f || h < 1f)
                return;

            Vector2 dir = Draw.FromAngle(_angle);
            float reach = Mathf.Abs(dir.x) * w + Mathf.Abs(dir.y) * h;
            Vector2 origin = new Vector2(w, h) * 0.5f - dir * reach * 0.62f;
            Draw.Sparks(ctx.painter2D, origin, _angle, _spread, _count, reach * 0.42f, reach * 1.05f,
                Mathf.Max(1.6f, reach * 0.11f), Palette.Orange);
        }
    }

    /// <summary>Subrayado a mano.</summary>
    public sealed class Swoosh : VisualElement
    {
        public Swoosh()
        {
            AddToClassList("swoosh");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        void OnGenerate(MeshGenerationContext ctx)
        {
            if (contentRect.width < 1f || contentRect.height < 1f)
                return;
            Draw.Swoosh(ctx.painter2D, new Rect(0f, 0f, contentRect.width, contentRect.height), 2.4f, Palette.Orange);
        }
    }

    /// <summary>Corazón de vida: relleno si está disponible, vacío si se perdió.</summary>
    public sealed class HeartIcon : VisualElement
    {
        bool _filled = true;

        public bool Filled
        {
            get => _filled;
            set
            {
                if (_filled == value)
                    return;
                _filled = value;
                MarkDirtyRepaint();
            }
        }

        public HeartIcon()
        {
            AddToClassList("heart");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        void OnGenerate(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 1f || h < 1f)
                return;

            var p = ctx.painter2D;
            float stroke = Mathf.Max(1.6f, w * 0.085f);
            var rect = new Rect(stroke, stroke, w - stroke * 2f, h - stroke * 2f);

            if (_filled)
            {
                p.fillColor = Palette.Orange;
                p.BeginPath();
                Draw.TraceHeart(p, rect);
                p.Fill();

                // Brillo pequeño arriba a la izquierda.
                p.strokeColor = Palette.OrangeLight;
                p.lineWidth = stroke * 0.9f;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(rect.xMin + rect.width * 0.20f, rect.yMin + rect.height * 0.34f));
                p.QuadraticCurveTo(
                    new Vector2(rect.xMin + rect.width * 0.20f, rect.yMin + rect.height * 0.20f),
                    new Vector2(rect.xMin + rect.width * 0.32f, rect.yMin + rect.height * 0.18f));
                p.Stroke();
            }

            p.strokeColor = Palette.Ink;
            p.lineWidth = stroke;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            Draw.TraceHeart(p, rect);
            p.Stroke();
        }
    }

    /// <summary>Logotipo: la palabra TRAZO con chispas, subrayado y un lápiz que lo dibuja.</summary>
    public sealed class LogoView : VisualElement
    {
        readonly float _size;

        public LogoView(float fontSize)
        {
            _size = fontSize;
            AddToClassList("logo");
            pickingMode = PickingMode.Ignore;

            var label = new Label("TRAZO");
            label.AddToClassList("logo__text");
            label.pickingMode = PickingMode.Ignore;
            label.style.fontSize = fontSize;
            label.style.marginLeft = fontSize * 0.42f;
            label.style.marginRight = fontSize * 0.62f;
            label.style.marginBottom = fontSize * 0.16f;
            Add(label);

            generateVisualContent += OnGenerate;
        }

        void OnGenerate(MeshGenerationContext ctx)
        {
            float w = contentRect.width;
            float h = contentRect.height;
            if (w < 1f || h < 1f)
                return;

            var p = ctx.painter2D;
            float s = _size;

            Draw.Sparks(p, new Vector2(s * 0.44f, h * 0.50f), 180f, 80f, 3, s * 0.13f, s * 0.34f,
                Mathf.Max(1.6f, s * 0.045f), Palette.Orange);

            // Subrayado: empieza naranja y termina en grafito bajo la punta del lápiz.
            Vector2 tip = new Vector2(w - s * 0.50f, h - s * 0.07f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Palette.Orange, 0f),
                    new GradientColorKey(Palette.Orange, 0.45f),
                    new GradientColorKey(Palette.Graphite, 0.8f),
                    new GradientColorKey(Palette.Graphite, 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            p.strokeGradient = gradient;
            p.lineWidth = Mathf.Max(2f, s * 0.05f);
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(s * 0.40f, h - s * 0.04f));
            p.BezierCurveTo(
                new Vector2(w * 0.30f, h - s * 0.30f),
                new Vector2(w * 0.55f, h - s * 0.02f),
                tip);
            p.Stroke();
            p.strokeGradient = null;

            Draw.Pencil(p, tip, 132f, s * 0.60f, s * 0.17f);
        }
    }
}
