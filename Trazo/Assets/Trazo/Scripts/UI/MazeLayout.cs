using Trazo.Core;
using UnityEngine;

namespace Trazo.UI
{
    /// <summary>
    /// Cuánto puede medir la celda de un laberinto para que quepa entero en el área de juego,
    /// con sitio alrededor para el lápiz que espera en la entrada y para el rótulo de salida.
    /// Es cálculo puro, sin interfaz, para poder comprobar en las pruebas que ningún nivel deja
    /// las celdas demasiado pequeñas.
    /// </summary>
    public static class MazeLayout
    {
        // Sitio que hay que dejar libre fuera del mapa, en celdas: tras la entrada, para el
        // lápiz y sus chispas; tras la salida, para las chispas y el rótulo «SALIDA».
        public const float EntranceReserve = 1.45f;
        public const float ExitReserve = 0.7f;
        public const float ExitLabelLength = 90f;
        public const float ExitLabelThickness = 22f;

        // Cuánto del margen lateral de la pantalla pueden ocupar el lápiz, el rótulo y, en los
        // mapas anchos, las paredes. Quedan libres 8 unidades hasta el borde.
        public const float SideOverflow = 18f;

        // Columnas que caben con celdas cómodas sin salirse del ancho de la cabecera.
        public const float RoomyCols = 8f;

        // En los primeros niveles, con pocas celdas, el mapa no se estira hasta llenar la pantalla.
        public const float MaxCell = 58f;

        // Un respiro arriba y abajo para que las paredes no rocen la cabecera ni las flechas.
        const float EndPadding = 6f;

        /// <summary>Tamaño de celda, en unidades del panel, para un área de juego dada.</summary>
        public static float CellSize(int cols, int rows, Direction entranceSide, Direction exitSide,
            float width, float height)
        {
            // Reserva en cada borde, indexada por Direction: una parte proporcional a la celda
            // y otra fija (el rótulo de salida no encoge con el mapa).
            var inCells = new float[4];
            var inPixels = new float[4];
            inCells[(int)entranceSide] += EntranceReserve;
            inCells[(int)exitSide] += ExitReserve;
            inPixels[(int)exitSide] += ExitLabelThickness + 2f;
            inPixels[(int)Direction.Up] += EndPadding;
            inPixels[(int)Direction.Down] += EndPadding;

            // El mapa va siempre centrado, esté donde esté la entrada o la salida: lo que un
            // borde necesita se deja libre también en el opuesto. Por eso cada borde limita
            // la celda como si su reserva estuviera a ambos lados. A izquierda y derecha, el
            // lápiz y el rótulo pueden invadir el margen de la pantalla.
            //
            // Las paredes también, pero solo en los mapas anchos y solo lo justo: hasta
            // RoomyCols columnas el mapa cabe holgado sin salirse; con más, se ensancha hacia
            // los márgenes para que las celdas (y el lápiz) encojan lo menos posible.
            float roomyCell = width / RoomyCols;
            float widest = Mathf.Max(width / cols, Mathf.Min((width + 2f * SideOverflow) / cols, roomyCell));
            float cell = Mathf.Min(widest, MaxCell);

            for (int side = 0; side < 4; side++)
            {
                bool lateral = side == (int)Direction.Left || side == (int)Direction.Right;
                float room = lateral ? width + 2f * SideOverflow : height;
                int count = lateral ? cols : rows;
                // El mapa completo siempre cabe: se ajusta al borde que más limite.
                cell = Mathf.Min(cell, (room - 2f * inPixels[side]) / (count + 2f * inCells[side]));
            }

            return cell;
        }
    }
}
