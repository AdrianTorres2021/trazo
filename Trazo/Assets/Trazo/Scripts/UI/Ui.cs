using System;
using System.Collections.Generic;
using Trazo.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>Atajos para construir la interfaz en código y animarla sin dependencias.</summary>
    public static class Ui
    {
        /// <summary>Se invoca al pulsar cualquier botón de menú (sonido de confirmación).</summary>
        public static Action ClickFeedback;

        public static T WithClass<T>(this T element, string classes) where T : VisualElement
        {
            foreach (var name in classes.Split(' '))
            {
                if (name.Length > 0)
                    element.AddToClassList(name);
            }

            return element;
        }

        public static T In<T>(this T element, VisualElement parent) where T : VisualElement
        {
            parent.Add(element);
            return element;
        }

        public static VisualElement Box(string classes)
        {
            return new VisualElement().WithClass(classes);
        }

        /// <summary>Contenedor que no intercepta toques.</summary>
        public static VisualElement Passive(string classes)
        {
            var box = Box(classes);
            box.pickingMode = PickingMode.Ignore;
            return box;
        }

        public static Label Text(string text, string classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            return label.WithClass(classes);
        }

        public static Button Button(string text, string classes, Action onClick)
        {
            var button = new Button(() =>
            {
                ClickFeedback?.Invoke();
                onClick?.Invoke();
            })
            {
                text = text,
                focusable = false,
            };
            return button.WithClass(classes);
        }

        /// <summary>Botón cuadrado con un icono dibujado.</summary>
        public static Button IconButton(Glyph glyph, string classes, Action onClick)
        {
            var button = Button(string.Empty, classes, onClick);
            button.Add(new GlyphIcon(glyph));
            return button;
        }

        /// <summary>Título flanqueado por chispas, como en los mockups.</summary>
        public static VisualElement SparkTitle(string text, string labelClasses, out Label label)
        {
            var row = Passive("row row--center spark-title");
            row.Add(new Sparks(180f).WithClass("sparks--title"));
            label = Text(text, labelClasses).In(row);
            row.Add(new Sparks(0f).WithClass("sparks--title"));
            return row;
        }

        /// <summary>Polilínea por los centros de las primeras celdas de la solución, para ilustraciones.</summary>
        public static List<Vector2> IllustrationTrace(MazeData maze, int cells)
        {
            var points = new List<Vector2> { maze.StartPosition };
            var path = maze.Solve();
            if (path == null)
                return points;
            for (int i = 0; i < path.Count && i < cells; i++)
                points.Add(new Vector2(path[i].x + 0.5f, path[i].y + 0.5f));
            return points;
        }

        public static float OutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>
        /// Reloj de las animaciones: tiempo real, salvo al grabar vídeo a fotogramas fijos
        /// (captureFramerate, que en el juego normal vale 0), donde manda el tiempo del vídeo.
        /// </summary>
        static float Now => Time.captureFramerate > 0 ? Time.time : Time.realtimeSinceStartup;

        /// <summary>
        /// Anima un valor de 0 a 1 en tiempo real (no depende de Time.timeScale), de modo que
        /// los avisos y la pausa se siguen moviendo aunque la partida esté detenida.
        /// </summary>
        public static void Animate(this VisualElement element, float duration, Action<float> apply, Func<float, float> ease = null)
        {
            ease = ease ?? OutCubic;
            float start = Now;
            apply(ease(0f));
            IVisualElementScheduledItem item = null;
            item = element.schedule.Execute(() =>
            {
                float t = duration <= 0f ? 1f : Mathf.Clamp01((Now - start) / duration);
                apply(ease(t));
                if (t >= 1f)
                    item.Pause();
            }).Every(10);
        }

        /// <summary>Pequeño rebote de escala para acusar un cambio.</summary>
        public static void Pop(this VisualElement element, float from = 1.3f, float duration = 0.22f)
        {
            element.Animate(duration, t =>
            {
                float s = Mathf.LerpUnclamped(from, 1f, t);
                element.style.scale = new Scale(new Vector3(s, s, 1f));
            }, OutBack);
        }

        public static void FadeIn(this VisualElement element, float duration = 0.16f)
        {
            element.Animate(duration, t => element.style.opacity = t);
        }

        public static void SetVisible(this VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
