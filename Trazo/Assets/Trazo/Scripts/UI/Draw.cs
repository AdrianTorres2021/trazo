using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>Trazos vectoriales compartidos por los elementos dibujados a mano.</summary>
    public static class Draw
    {
        public static Vector2 FromAngle(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        public static void Line(Painter2D p, Vector2 a, Vector2 b)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        public static void TraceRoundedRect(Painter2D p, Rect r, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            p.MoveTo(new Vector2(r.xMin + radius, r.yMin));
            p.LineTo(new Vector2(r.xMax - radius, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin + radius), radius);
            p.LineTo(new Vector2(r.xMax, r.yMax - radius));
            p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - radius, r.yMax), radius);
            p.LineTo(new Vector2(r.xMin + radius, r.yMax));
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMax - radius), radius);
            p.LineTo(new Vector2(r.xMin, r.yMin + radius));
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + radius, r.yMin), radius);
            p.ClosePath();
        }

        /// <summary>
        /// Chispas: rayitas cortas que irradian desde un origen alrededor de un ángulo central.
        /// </summary>
        public static void Sparks(Painter2D p, Vector2 origin, float angle, float spread, int count,
            float inner, float outer, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                Vector2 dir = FromAngle(angle + Mathf.Lerp(-spread * 0.5f, spread * 0.5f, t));
                // Las rayas de los extremos son algo más cortas, como en los mockups.
                float reach = Mathf.Lerp(outer, Mathf.Lerp(inner, outer, 0.72f), Mathf.Abs(t - 0.5f) * 2f);
                Line(p, origin + dir * inner, origin + dir * reach);
            }
        }

        /// <summary>Subrayado a mano: una curva suave ligeramente ascendente.</summary>
        public static void Swoosh(Painter2D p, Rect r, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + width, r.yMax - width));
            p.BezierCurveTo(
                new Vector2(r.xMin + r.width * 0.30f, r.yMin - r.height * 0.2f),
                new Vector2(r.xMin + r.width * 0.65f, r.yMin + r.height * 0.1f),
                new Vector2(r.xMax - width, r.yMin + r.height * 0.55f));
            p.Stroke();
        }

        /// <summary>Corazón inscrito en un rectángulo.</summary>
        public static void TraceHeart(Painter2D p, Rect r)
        {
            Vector2 P(float x, float y) => new Vector2(r.xMin + r.width * x, r.yMin + r.height * y);

            p.MoveTo(P(0.5f, 0.96f));
            p.BezierCurveTo(P(0.16f, 0.70f), P(0.0f, 0.48f), P(0.0f, 0.29f));
            p.BezierCurveTo(P(0.0f, 0.11f), P(0.13f, 0.0f), P(0.27f, 0.0f));
            p.BezierCurveTo(P(0.38f, 0.0f), P(0.46f, 0.07f), P(0.5f, 0.19f));
            p.BezierCurveTo(P(0.54f, 0.07f), P(0.62f, 0.0f), P(0.73f, 0.0f));
            p.BezierCurveTo(P(0.87f, 0.0f), P(1.0f, 0.11f), P(1.0f, 0.29f));
            p.BezierCurveTo(P(1.0f, 0.48f), P(0.84f, 0.70f), P(0.5f, 0.96f));
            p.ClosePath();
        }

        /// <summary>
        /// Lápiz con la punta en <paramref name="tip"/>. <paramref name="heading"/> es el ángulo
        /// hacia el que apunta la punta; el cuerpo queda detrás.
        /// </summary>
        public static void Pencil(Painter2D p, Vector2 tip, float heading, float length, float width, float alpha = 1f)
        {
            Vector2 u = FromAngle(heading);
            Vector2 v = new Vector2(-u.y, u.x);
            Vector2 P(float t, float s) => tip - u * (t * length) + v * (s * width * 0.5f);

            const float cone = 0.27f;
            const float band = 0.84f;
            const float cap = 0.93f;

            Color ink = Palette.Ink.WithAlpha(alpha);
            float outline = Mathf.Max(1f, width * 0.15f);

            // Madera de la punta.
            p.fillColor = Palette.Wood.WithAlpha(alpha);
            p.BeginPath();
            p.MoveTo(P(0f, 0f));
            p.LineTo(P(cone, 1f));
            p.LineTo(P(cone, -1f));
            p.ClosePath();
            p.Fill();

            // Mina.
            p.fillColor = ink;
            p.BeginPath();
            p.MoveTo(P(0f, 0f));
            p.LineTo(P(cone * 0.42f, 0.42f));
            p.LineTo(P(cone * 0.42f, -0.42f));
            p.ClosePath();
            p.Fill();

            // Cuerpo.
            p.fillColor = Palette.Orange.WithAlpha(alpha);
            p.BeginPath();
            p.MoveTo(P(cone, 1f));
            p.LineTo(P(band, 1f));
            p.LineTo(P(band, -1f));
            p.LineTo(P(cone, -1f));
            p.ClosePath();
            p.Fill();

            // Brillo del cuerpo.
            if (width >= 6f)
            {
                p.strokeColor = Palette.OrangeLight.WithAlpha(alpha);
                p.lineWidth = Mathf.Max(1f, width * 0.16f);
                p.lineCap = LineCap.Round;
                Line(p, P(cone + 0.07f, -0.3f), P(band - 0.07f, -0.3f));
            }

            // Remate.
            p.fillColor = Palette.OrangeDark.WithAlpha(alpha);
            p.BeginPath();
            p.MoveTo(P(band, 1f));
            p.LineTo(P(cap, 1f));
            p.BezierCurveTo(P(1.03f, 1f), P(1.03f, -1f), P(cap, -1f));
            p.LineTo(P(band, -1f));
            p.ClosePath();
            p.Fill();

            // Contorno.
            p.strokeColor = ink;
            p.lineWidth = outline;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(P(0f, 0f));
            p.LineTo(P(cone, 1f));
            p.LineTo(P(cap, 1f));
            p.BezierCurveTo(P(1.03f, 1f), P(1.03f, -1f), P(cap, -1f));
            p.LineTo(P(cone, -1f));
            p.ClosePath();
            p.Stroke();
            Line(p, P(cone, 1f), P(cone, -1f));
            Line(p, P(band, 1f), P(band, -1f));
        }
    }
}
