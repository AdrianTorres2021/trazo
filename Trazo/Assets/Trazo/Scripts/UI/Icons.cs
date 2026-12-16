using Trazo.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    public enum Glyph
    {
        Back,
        Pause,
        TurnLeft,
        TurnRight,
        Music,
        Sound,
        Pencil,
        Play,
    }

    /// <summary>Iconos de línea dibujados a mano alzada. El color sale de la propiedad USS "color".</summary>
    public sealed class GlyphIcon : VisualElement
    {
        readonly Glyph _glyph;
        bool _crossed;

        /// <summary>Tacha el icono (música o efectos silenciados).</summary>
        public bool Crossed
        {
            get => _crossed;
            set
            {
                if (_crossed == value)
                    return;
                _crossed = value;
                MarkDirtyRepaint();
            }
        }

        public GlyphIcon(Glyph glyph)
        {
            _glyph = glyph;
            AddToClassList("glyph");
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
            Color color = resolvedStyle.color;
            Vector2 P(float x, float y) => new Vector2(w * x, h * y);

            p.strokeColor = color;
            p.fillColor = color;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            switch (_glyph)
            {
                case Glyph.Back:
                    p.lineWidth = Mathf.Max(2.5f, w * 0.14f);
                    p.BeginPath();
                    p.MoveTo(P(0.64f, 0.18f));
                    p.LineTo(P(0.32f, 0.50f));
                    p.LineTo(P(0.64f, 0.82f));
                    p.Stroke();
                    break;

                case Glyph.Pause:
                    p.lineWidth = Mathf.Max(2.5f, w * 0.17f);
                    Draw.Line(p, P(0.34f, 0.24f), P(0.34f, 0.76f));
                    Draw.Line(p, P(0.66f, 0.24f), P(0.66f, 0.76f));
                    break;

                case Glyph.TurnLeft:
                case Glyph.TurnRight:
                {
                    // Flecha que sube y dobla hacia el lado del giro.
                    float m = _glyph == Glyph.TurnLeft ? 1f : -1f;
                    Vector2 Q(float x, float y) => new Vector2(w * (0.5f + (x - 0.5f) * m), h * y);
                    p.lineWidth = Mathf.Max(2.5f, w * 0.10f);
                    p.BeginPath();
                    p.MoveTo(Q(0.78f, 0.92f));
                    p.LineTo(Q(0.78f, 0.50f));
                    p.ArcTo(Q(0.78f, 0.30f), Q(0.58f, 0.30f), w * 0.16f);
                    p.LineTo(Q(0.16f, 0.30f));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(Q(0.38f, 0.08f));
                    p.LineTo(Q(0.16f, 0.30f));
                    p.LineTo(Q(0.38f, 0.52f));
                    p.Stroke();
                    break;
                }

                case Glyph.Music:
                    p.lineWidth = Mathf.Max(2f, w * 0.10f);
                    p.BeginPath();
                    p.MoveTo(P(0.40f, 0.74f));
                    p.LineTo(P(0.40f, 0.20f));
                    p.LineTo(P(0.78f, 0.12f));
                    p.LineTo(P(0.78f, 0.64f));
                    p.Stroke();
                    FillCircle(p, P(0.29f, 0.76f), w * 0.13f);
                    FillCircle(p, P(0.67f, 0.66f), w * 0.13f);
                    break;

                case Glyph.Sound:
                    p.lineWidth = Mathf.Max(2f, w * 0.09f);
                    p.BeginPath();
                    p.MoveTo(P(0.14f, 0.38f));
                    p.LineTo(P(0.30f, 0.38f));
                    p.LineTo(P(0.50f, 0.18f));
                    p.LineTo(P(0.50f, 0.82f));
                    p.LineTo(P(0.30f, 0.62f));
                    p.LineTo(P(0.14f, 0.62f));
                    p.ClosePath();
                    p.Fill();
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(P(0.50f, 0.50f), w * 0.20f, Angle.Degrees(-50f), Angle.Degrees(50f));
                    p.Stroke();
                    p.BeginPath();
                    p.Arc(P(0.50f, 0.50f), w * 0.36f, Angle.Degrees(-50f), Angle.Degrees(50f));
                    p.Stroke();
                    break;

                case Glyph.Play:
                    // Triángulo macizo con las esquinas redondeadas por el propio trazo. Va un
                    // poco a la derecha del centro: así se ve centrado dentro de un círculo.
                    p.lineWidth = Mathf.Max(2f, w * 0.12f);
                    p.BeginPath();
                    p.MoveTo(P(0.36f, 0.24f));
                    p.LineTo(P(0.78f, 0.50f));
                    p.LineTo(P(0.36f, 0.76f));
                    p.ClosePath();
                    p.Fill();
                    p.Stroke();
                    break;

                case Glyph.Pencil:
                    // El mismo lápiz del mapa, en diagonal y con la punta abajo a la derecha,
                    // para que la tachadura lo cruce en lugar de taparlo.
                    Draw.Pencil(p, P(0.86f, 0.86f), 45f, w * 1.02f, w * 0.30f);
                    p.strokeColor = color;
                    break;
            }

            if (_crossed)
            {
                p.strokeColor = color;
                p.lineWidth = Mathf.Max(2f, w * 0.10f);
                Draw.Line(p, P(0.12f, 0.88f), P(0.88f, 0.12f));
            }
        }

        static void FillCircle(Painter2D p, Vector2 center, float radius)
        {
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p.ClosePath();
            p.Fill();
        }
    }

    /// <summary>
    /// Ilustración de las tarjetas de dificultad: un laberinto pequeño con el lápiz en la
    /// entrada y una, dos o tres rayas de velocidad.
    /// </summary>
    public sealed class DifficultyIcon : VisualElement
    {
        // Paredes interiores del laberinto en miniatura, en una rejilla de 4 × 4.
        static readonly float[] MiniWalls =
        {
            0f, 1f, 1f, 1f,   2f, 1f, 3f, 1f,   2f, 1f, 2f, 2f,
            1f, 2f, 2f, 2f,   1f, 2f, 1f, 3f,   3f, 2f, 4f, 2f,
            2f, 3f, 3f, 3f,   3f, 3f, 3f, 4f,
        };

        readonly int _lines;

        public DifficultyIcon(Difficulty difficulty)
        {
            _lines = (int)difficulty + 1;
            AddToClassList("difficulty-icon");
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
            float side = Mathf.Min(h * 0.74f, w * 0.66f);
            float cell = side / 4f;
            Vector2 origin = new Vector2(2f, h - side - 2f);
            Vector2 G(float x, float y) => origin + new Vector2(x, y) * cell;

            p.strokeColor = Palette.Ink;
            p.lineWidth = Mathf.Max(1.6f, cell * 0.16f);
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            // Contorno con la entrada arriba (columna 2) y la salida abajo (columna 1).
            p.BeginPath();
            p.MoveTo(G(2f, 0f));
            p.LineTo(G(0f, 0f));
            p.LineTo(G(0f, 4f));
            p.LineTo(G(1f, 4f));
            p.MoveTo(G(2f, 4f));
            p.LineTo(G(4f, 4f));
            p.LineTo(G(4f, 0f));
            p.LineTo(G(3f, 0f));
            p.Stroke();

            p.BeginPath();
            for (int i = 0; i < MiniWalls.Length; i += 4)
            {
                p.MoveTo(G(MiniWalls[i], MiniWalls[i + 1]));
                p.LineTo(G(MiniWalls[i + 2], MiniWalls[i + 3]));
            }

            p.Stroke();

            Draw.Pencil(p, G(2.5f, 0.15f), 90f, cell * 1.25f, cell * 0.42f);

            // Rayas de velocidad a la derecha del laberinto.
            p.strokeColor = Palette.Ink;
            p.lineWidth = Mathf.Max(1.6f, cell * 0.14f);
            float x0 = origin.x + side + cell * 0.55f;
            float yMid = origin.y + side * 0.5f;
            float gap = cell * 0.42f;
            float top = yMid - gap * (_lines - 1) * 0.5f;
            for (int i = 0; i < _lines; i++)
            {
                float y = top + gap * i;
                float len = cell * (1.05f - i * 0.12f);
                Draw.Line(p, new Vector2(x0 + i * 1.5f, y + 1.5f), new Vector2(x0 + i * 1.5f + len, y - 1.5f));
            }
        }
    }
}
