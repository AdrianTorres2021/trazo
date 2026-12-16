using Trazo.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>
    /// Árbol completo de la interfaz: fondo de papel, área segura y las pantallas, de las que
    /// solo una es visible a la vez.
    /// </summary>
    public sealed class TrazoUI
    {
        readonly VisualElement _root;
        readonly VisualElement _safeArea;
        Rect _appliedSafeArea;
        Vector2 _appliedPanelSize;

        public HomeScreen Home { get; }
        public DifficultyScreen Difficulty { get; }
        public HowToScreen HowTo { get; }
        public PlayScreen Play { get; }
        public VisualElement Current { get; private set; }

        public TrazoUI(VisualElement documentRoot, MazeData illustration)
        {
            _root = Ui.Box("trazo-root fill");
            documentRoot.Add(_root);

            _root.Add(new PaperBackground().WithClass("fill"));

            _safeArea = Ui.Passive("safe-area fill").In(_root);

            Home = new HomeScreen(illustration).In(_safeArea);
            Difficulty = new DifficultyScreen().In(_safeArea);
            HowTo = new HowToScreen(illustration).In(_safeArea);
            Play = new PlayScreen().In(_safeArea);

            foreach (var screen in _safeArea.Children())
                screen.SetVisible(false);
        }

        public void Show(VisualElement screen)
        {
            if (Current == screen)
                return;

            Current?.SetVisible(false);
            Current = screen;
            screen.SetVisible(true);
            screen.FadeIn();
        }

        /// <summary>
        /// Mantiene el contenido dentro del área segura (muescas, esquinas redondeadas y barra
        /// de gestos). Se llama cada fotograma; solo actúa cuando algo cambia.
        /// </summary>
        public void UpdateSafeArea()
        {
            Rect safe = Screen.safeArea;
            var panelSize = new Vector2(_root.resolvedStyle.width, _root.resolvedStyle.height);
            if (float.IsNaN(panelSize.x) || panelSize.x < 1f || Screen.width < 1 || Screen.height < 1)
                return;
            if (safe == _appliedSafeArea && panelSize == _appliedPanelSize)
                return;

            _appliedSafeArea = safe;
            _appliedPanelSize = panelSize;

            float scaleX = panelSize.x / Screen.width;
            float scaleY = panelSize.y / Screen.height;
            _safeArea.style.paddingLeft = Mathf.Max(0f, safe.xMin) * scaleX;
            _safeArea.style.paddingRight = Mathf.Max(0f, Screen.width - safe.xMax) * scaleX;
            _safeArea.style.paddingTop = Mathf.Max(0f, Screen.height - safe.yMax) * scaleY;
            _safeArea.style.paddingBottom = Mathf.Max(0f, safe.yMin) * scaleY;
        }
    }
}
