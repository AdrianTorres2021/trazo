using System.Collections.Generic;
using Trazo.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>
    /// Dibuja un laberinto, el trazo del jugador y el lápiz. Las paredes van en una capa que
    /// solo se repinta al cambiar de laberinto; el trazo y el lápiz, en otra que se repinta
    /// cada fotograma mientras el puntero avanza.
    /// </summary>
    public sealed class MazeView : VisualElement
    {
        readonly VisualElement _wallLayer;
        readonly VisualElement _traceLayer;
        readonly List<Vector2> _staticTrace = new List<Vector2>();

        MazeData _maze;
        IReadOnlyList<Vector2> _corners;
        Vector2 _head;
        bool _hasHead;

        bool _pencilVisible;
        Vector2 _pencilTip;
        float _pencilAngle = 90f;
        float _pencilTargetAngle = 90f;

        bool _entranceSparks;
        bool _exitSparks = true;

        bool _burstActive;
        Vector2 _burstAt;
        float _burstTime;

        float _shakeTime = -1f;

        /// <summary>Mitad del grosor de pared y de trazo en fracción de celda; coincide con las colisiones.</summary>
        public float WallHalfWidth = 0.045f;
        public float TraceHalfWidth = 0.028f;

        /// <summary>Radio del puntero en fracción de celda: el tamaño del punto cuando el lápiz está oculto.</summary>
        public float PointerRadius = 0.06f;

        /// <summary>Largo del lápiz en celdas.</summary>
        public float PencilLength = 0.95f;

        bool _pencilBody = true;
        bool _heartVisible;

        /// <summary>Muestra el corazón del laberinto, si lo tiene y aún no se ha recogido.</summary>
        public bool HeartVisible
        {
            get => _heartVisible;
            set
            {
                if (_heartVisible == value)
                    return;
                _heartVisible = value;
                _traceLayer.MarkDirtyRepaint();
            }
        }

        /// <summary>
        /// Con false, el dibujo del lápiz se sustituye por un punto del tamaño real del puntero,
        /// para quien prefiera ver solo el trazo.
        /// </summary>
        public bool PencilBodyVisible
        {
            get => _pencilBody;
            set
            {
                if (_pencilBody == value)
                    return;
                _pencilBody = value;
                _traceLayer.MarkDirtyRepaint();
            }
        }

        public MazeData Maze
        {
            get => _maze;
            set
            {
                _maze = value;
                _wallLayer.MarkDirtyRepaint();
                _traceLayer.MarkDirtyRepaint();
            }
        }

        public bool EntranceSparks
        {
            get => _entranceSparks;
            set
            {
                if (_entranceSparks == value)
                    return;
                _entranceSparks = value;
                _traceLayer.MarkDirtyRepaint();
            }
        }

        public bool ExitSparks
        {
            get => _exitSparks;
            set
            {
                if (_exitSparks == value)
                    return;
                _exitSparks = value;
                _wallLayer.MarkDirtyRepaint();
            }
        }

        /// <summary>Tamaño de una celda en unidades del panel.</summary>
        public float CellSize
        {
            get
            {
                if (_maze == null)
                    return 0f;
                return Mathf.Min(contentRect.width / _maze.Cols, contentRect.height / _maze.Rows);
            }
        }

        public MazeView()
        {
            AddToClassList("maze");
            pickingMode = PickingMode.Ignore;

            _wallLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            _wallLayer.AddToClassList("fill");
            _wallLayer.AddToClassList("maze__walls");
            _wallLayer.generateVisualContent += DrawWalls;
            Add(_wallLayer);

            _traceLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            _traceLayer.AddToClassList("fill");
            _traceLayer.generateVisualContent += DrawTrace;
            Add(_traceLayer);
        }

        /// <summary>Convierte un punto en unidades de celda a coordenadas locales del elemento.</summary>
        public Vector2 ToLocal(Vector2 mazePoint)
        {
            float cell = CellSize;
            if (_maze == null)
                return Vector2.zero;
            float offsetX = (contentRect.width - cell * _maze.Cols) * 0.5f;
            float offsetY = (contentRect.height - cell * _maze.Rows) * 0.5f;
            return new Vector2(offsetX + mazePoint.x * cell, offsetY + mazePoint.y * cell);
        }

        /// <summary>Trazo en vivo: los vértices de la simulación más la posición actual del puntero.</summary>
        public void SetLiveTrace(IReadOnlyList<Vector2> corners, Vector2 head)
        {
            _corners = corners;
            _head = head;
            _hasHead = true;
            _traceLayer.MarkDirtyRepaint();
        }

        /// <summary>Trazo fijo para las ilustraciones.</summary>
        public void SetStaticTrace(IEnumerable<Vector2> points)
        {
            _staticTrace.Clear();
            _staticTrace.AddRange(points);
            _corners = _staticTrace;
            _hasHead = false;
            _traceLayer.MarkDirtyRepaint();
        }

        public void ClearTrace()
        {
            _corners = null;
            _hasHead = false;
            _traceLayer.MarkDirtyRepaint();
        }

        /// <summary>Coloca el lápiz con la punta en un punto del laberinto.</summary>
        /// <param name="snap">Si es false, el dibujo gira con suavidad hacia el nuevo ángulo.</param>
        public void SetPencil(Vector2 tip, float angle, bool snap = false)
        {
            _pencilVisible = true;
            _pencilTip = tip;
            _pencilTargetAngle = angle;
            if (snap)
                _pencilAngle = angle;
            _traceLayer.MarkDirtyRepaint();
        }

        public void HidePencil()
        {
            _pencilVisible = false;
            _traceLayer.MarkDirtyRepaint();
        }

        /// <summary>Lanza un estallido de chispas (choque o victoria).</summary>
        public void Burst(Vector2 mazePoint)
        {
            _burstActive = true;
            _burstAt = mazePoint;
            _burstTime = 0f;
            _traceLayer.MarkDirtyRepaint();
        }

        /// <summary>Sacude el mapa un instante para acusar el choque.</summary>
        public void Shake()
        {
            _shakeTime = 0f;
        }

        /// <summary>Avanza las animaciones visuales. No afecta a la simulación.</summary>
        public void Tick(float deltaTime)
        {
            if (!Mathf.Approximately(_pencilAngle, _pencilTargetAngle))
            {
                _pencilAngle = Mathf.MoveTowardsAngle(_pencilAngle, _pencilTargetAngle, 900f * deltaTime);
                _traceLayer.MarkDirtyRepaint();
            }

            if (_burstActive)
            {
                _burstTime += deltaTime;
                if (_burstTime >= BurstSeconds)
                    _burstActive = false;
                _traceLayer.MarkDirtyRepaint();
            }

            if (_shakeTime >= 0f)
            {
                _shakeTime += deltaTime;
                if (_shakeTime >= ShakeSeconds)
                {
                    _shakeTime = -1f;
                    style.translate = new Translate(0f, 0f);
                }
                else
                {
                    float decay = 1f - _shakeTime / ShakeSeconds;
                    float x = Mathf.Sin(_shakeTime * 85f) * 5f * decay;
                    float y = Mathf.Cos(_shakeTime * 67f) * 3f * decay;
                    style.translate = new Translate(x, y);
                }
            }
        }

        const float BurstSeconds = 0.45f;
        const float ShakeSeconds = 0.3f;

        void DrawWalls(MeshGenerationContext ctx)
        {
            if (_maze == null || contentRect.width < 1f || contentRect.height < 1f)
                return;

            var p = ctx.painter2D;
            float cell = CellSize;

            p.strokeColor = Palette.Ink;
            p.lineWidth = Mathf.Max(1.5f, WallHalfWidth * 2f * cell);
            p.lineCap = LineCap.Round;
            p.BeginPath();
            var walls = _maze.Walls;
            for (int i = 0; i < walls.Count; i++)
            {
                p.MoveTo(ToLocal(walls[i].A));
                p.LineTo(ToLocal(walls[i].B));
            }

            p.Stroke();

            if (_exitSparks)
            {
                Vector2 exit = ToLocal(_maze.ExitPosition);
                Draw.Sparks(p, exit, _maze.ExitHeading.ToAngle(), 62f, 3, cell * 0.22f, cell * 0.56f, Mathf.Max(1.6f, cell * 0.07f), Palette.Orange);
            }
        }

        void DrawTrace(MeshGenerationContext ctx)
        {
            if (_maze == null || contentRect.width < 1f || contentRect.height < 1f)
                return;

            var p = ctx.painter2D;
            float cell = CellSize;

            if (_heartVisible && _maze.HasHeart)
            {
                // El corazón que se puede recoger, en el centro de su celda y bajo el trazo.
                Vector2 center = ToLocal(_maze.HeartPosition);
                float size = cell * 0.5f;
                var rect = new Rect(center.x - size * 0.5f, center.y - size * 0.46f, size, size * 0.92f);
                p.fillColor = Palette.Orange;
                p.BeginPath();
                Draw.TraceHeart(p, rect);
                p.Fill();
                p.strokeColor = Palette.Ink;
                p.lineWidth = Mathf.Max(1.4f, size * 0.09f);
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                Draw.TraceHeart(p, rect);
                p.Stroke();
            }

            if (_corners != null && _corners.Count > 0 && (_hasHead || _corners.Count > 1))
            {
                p.strokeColor = Palette.Graphite;
                p.lineWidth = Mathf.Max(1.2f, TraceHalfWidth * 2f * cell);
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(ToLocal(_corners[0]));
                for (int i = 1; i < _corners.Count; i++)
                    p.LineTo(ToLocal(_corners[i]));
                if (_hasHead)
                    p.LineTo(ToLocal(_head));
                p.Stroke();
            }

            if (_pencilVisible)
            {
                Vector2 tip = ToLocal(_pencilTip);
                float length = PencilLength * cell;
                Vector2 sparksAt;
                if (_pencilBody)
                {
                    Draw.Pencil(p, tip, _pencilAngle, length, length * 0.27f);
                    sparksAt = tip - Draw.FromAngle(_pencilAngle) * (length * 0.9f);
                }
                else
                {
                    // Sin lápiz queda un punto del tamaño real del puntero al final del trazo.
                    p.fillColor = Palette.Orange;
                    p.BeginPath();
                    p.Arc(tip, Mathf.Max(2.2f, PointerRadius * cell), Angle.Degrees(0f), Angle.Degrees(360f));
                    p.ClosePath();
                    p.Fill();
                    sparksAt = tip - Draw.FromAngle(_pencilAngle) * (cell * 0.12f);
                }

                if (_entranceSparks)
                {
                    // Chispas sobre el extremo del lápiz (o del punto) mientras espera en la entrada.
                    Draw.Sparks(p, sparksAt, _pencilAngle + 180f, 64f, 3, cell * 0.24f, cell * 0.58f,
                        Mathf.Max(1.6f, cell * 0.07f), Palette.Orange);
                }
            }

            if (_burstActive)
            {
                float t = Mathf.Clamp01(_burstTime / BurstSeconds);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                float inner = cell * Mathf.Lerp(0.18f, 0.62f, eased);
                float outer = cell * Mathf.Lerp(0.34f, 0.95f, eased);
                Draw.Sparks(p, ToLocal(_burstAt), 0f, 315f, 8, inner, outer,
                    Mathf.Max(1.6f, cell * 0.08f), Palette.Orange.WithAlpha(1f - t * t));
            }
        }
    }
}
