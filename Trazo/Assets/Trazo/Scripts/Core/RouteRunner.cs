using System.Collections.Generic;
using UnityEngine;

namespace Trazo.Core
{
    /// <summary>
    /// Piloto automático: recorre una ruta de celdas con las reglas reales del juego (avance
    /// continuo, giros de 90°, choque con paredes y con el propio trazo). El generador lo usa
    /// para no entregar nunca un laberinto que no se pueda completar.
    /// </summary>
    public static class RouteRunner
    {
        /// <summary>
        /// Indica si siguiendo <paramref name="route"/> por el centro de los pasillos se llega
        /// de la entrada a la salida sin chocar.
        /// </summary>
        /// <param name="mustCollectHeart">Exige además pasar por el corazón del laberinto.</param>
        public static bool CanComplete(MazeData maze, IReadOnlyList<Vector2Int> route, bool mustCollectHeart)
        {
            if (route == null || route.Count == 0)
                return false;
            if (route[0] != maze.EntranceCell || route[route.Count - 1] != maze.ExitCell)
                return false;

            var sim = new TraceSimulation(maze);
            if (mustCollectHeart)
            {
                if (!maze.HasHeart)
                    return false;
                sim.Pickup = maze.HeartPosition;
            }

            // Del borde al centro de la celda de entrada.
            if (sim.Advance(0.5f) != TraceStatus.Running)
                return false;

            for (int i = 0; i + 1 < route.Count; i++)
            {
                if (!Steer(sim, route[i + 1] - route[i]))
                    return false;
                if (sim.Advance(1f) != TraceStatus.Running)
                    return false;
            }

            if (!Steer(sim, maze.ExitHeading.ToCellOffset()))
                return false;
            if (sim.Advance(1f) != TraceStatus.Finished)
                return false;

            return !mustCollectHeart || sim.PickupCollected;
        }

        /// <summary>Orienta el puntero hacia el paso siguiente. Falla si exige una media vuelta.</summary>
        static bool Steer(TraceSimulation sim, Vector2Int step)
        {
            if (sim.Heading.ToCellOffset() == step)
                return true;
            if (sim.Heading.TurnLeft().ToCellOffset() == step)
                return sim.Turn(true);
            if (sim.Heading.TurnRight().ToCellOffset() == step)
                return sim.Turn(false);
            return false;
        }
    }
}
