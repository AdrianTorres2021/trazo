using System.Collections.Generic;
using UnityEngine;

namespace Trazo.Core
{
    public enum TraceStatus
    {
        Running,
        CrashedWall,
        CrashedSelf,
        Finished,
    }

    /// <summary>
    /// Simulación de un intento: el puntero avanza en línea recta, gira 90° a petición y
    /// deja un trazo permanente. No depende de la interfaz; todo va en unidades de celda.
    /// </summary>
    public sealed class TraceSimulation
    {
        // Paso máximo de integración. Es menor que cualquier umbral de colisión, así que
        // el puntero no puede atravesar una pared o el trazo entre dos comprobaciones.
        const float MaxStep = 0.04f;

        readonly MazeData _maze;
        readonly List<Vector2> _corners = new List<Vector2>();

        /// <summary>Radio efectivo del puntero (la punta del lápiz), no de su dibujo.</summary>
        public float PointerRadius = 0.06f;
        public float WallHalfWidth = 0.045f;
        public float TraceHalfWidth = 0.028f;

        /// <summary>
        /// Punto que se recoge al pasar cerca (el corazón del laberinto), o null si no hay.
        /// No se borra con <see cref="Reset"/>: quien lo pone decide cuándo deja de estar.
        /// </summary>
        public Vector2? Pickup;
        /// <summary>Distancia a la que se recoge: basta con pasar por su celda, sin apurar.</summary>
        public float PickupRadius = 0.4f;
        /// <summary>El puntero pasó por <see cref="Pickup"/> en este intento.</summary>
        public bool PickupCollected { get; private set; }

        public MazeData Maze => _maze;
        public Vector2 Head { get; private set; }
        public Direction Heading { get; private set; }
        public TraceStatus Status { get; private set; }
        public float DistanceTravelled { get; private set; }
        public int TurnCount { get; private set; }

        /// <summary>Vértices del trazo: el punto de partida y cada giro. El último tramo va hasta <see cref="Head"/>.</summary>
        public IReadOnlyList<Vector2> Corners => _corners;

        public bool IsCrashed => Status == TraceStatus.CrashedWall || Status == TraceStatus.CrashedSelf;

        public TraceSimulation(MazeData maze)
        {
            _maze = maze;
            Reset();
        }

        /// <summary>Vuelve a la entrada y borra todo el trazo.</summary>
        public void Reset()
        {
            _corners.Clear();
            Head = _maze.StartPosition;
            _corners.Add(Head);
            Heading = _maze.StartHeading;
            Status = TraceStatus.Running;
            DistanceTravelled = 0f;
            TurnCount = 0;
            PickupCollected = false;
        }

        /// <summary>Gira 90° respecto al avance actual. Devuelve false si el intento ya terminó.</summary>
        public bool Turn(bool left)
        {
            if (Status != TraceStatus.Running)
                return false;

            // Sin avance desde el último vértice no se crea un tramo de longitud cero.
            if ((Head - _corners[_corners.Count - 1]).sqrMagnitude > 1e-8f)
                _corners.Add(Head);

            Heading = left ? Heading.TurnLeft() : Heading.TurnRight();
            TurnCount++;
            return true;
        }

        /// <summary>Avanza la distancia indicada, deteniéndose en el primer choque o al salir.</summary>
        public TraceStatus Advance(float distance)
        {
            while (distance > 0f && Status == TraceStatus.Running)
            {
                float step = Mathf.Min(distance, MaxStep);
                distance -= step;
                Head += Heading.ToVector() * step;
                DistanceTravelled += step;
                Status = Evaluate();

                // Lo recogido en el mismo paso en que se choca no cuenta.
                if (Pickup.HasValue && !PickupCollected && !IsCrashed &&
                    (Head - Pickup.Value).sqrMagnitude < PickupRadius * PickupRadius)
                    PickupCollected = true;
            }

            return Status;
        }

        TraceStatus Evaluate()
        {
            // Cruzar la línea del borde por el hueco de salida termina el laberinto.
            if (_maze.HasExited(Head))
                return TraceStatus.Finished;

            // Volver a salir por la entrada cuenta como chocar con el borde cerrado.
            if (_maze.IsOutside(Head))
                return TraceStatus.CrashedWall;

            float wallLimit = PointerRadius + WallHalfWidth;
            float wallLimitSqr = wallLimit * wallLimit;
            var walls = _maze.Walls;
            for (int i = 0; i < walls.Count; i++)
            {
                if (SqrDistanceToSegment(Head, walls[i].A, walls[i].B) < wallLimitSqr)
                    return TraceStatus.CrashedWall;
            }

            float selfLimit = PointerRadius + TraceHalfWidth;
            float selfLimitSqr = selfLimit * selfLimit;
            int lastCompleted = _corners.Count - 2;
            for (int i = 0; i <= lastCompleted; i++)
            {
                Vector2 a = _corners[i];
                Vector2 b = _corners[i + 1];

                if (i == lastCompleted)
                {
                    // El tramo recién terminado toca al puntero en el vértice del giro.
                    // Se recorta su extremo para que esa unión no cuente como choque,
                    // pero volver sobre él (media vuelta) sí lo sea.
                    float length = (b - a).magnitude;
                    float trim = selfLimit * 1.05f;
                    if (length <= trim)
                        continue;
                    b -= (b - a) / length * trim;
                }

                if (SqrDistanceToSegment(Head, a, b) < selfLimitSqr)
                    return TraceStatus.CrashedSelf;
            }

            return TraceStatus.Running;
        }

        static float SqrDistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            if (lengthSqr < 1e-12f)
                return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr);
            return (p - (a + ab * t)).sqrMagnitude;
        }
    }
}
