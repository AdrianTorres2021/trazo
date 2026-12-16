using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trazo.Core
{
    /// <summary>Tramo de pared entre dos puntos de la cuadrícula, en unidades de celda.</summary>
    public readonly struct WallSegment
    {
        public readonly Vector2 A;
        public readonly Vector2 B;

        public WallSegment(Vector2 a, Vector2 b)
        {
            A = a;
            B = b;
        }
    }

    /// <summary>
    /// Laberinto ortogonal con una entrada y una salida, cada una en cualquiera de los cuatro
    /// bordes. Las coordenadas van en unidades de celda: (0,0) es la esquina superior
    /// izquierda, x crece hacia la derecha e y hacia abajo. Un borde se nombra con la
    /// dirección hacia la que mira: Up es el superior, Down el inferior.
    /// </summary>
    public sealed class MazeData
    {
        // _wallAbove[y, x]: pared horizontal sobre la celda (x, y); y va de 0 a Rows.
        readonly bool[,] _wallAbove;
        // _wallLeft[y, x]: pared vertical a la izquierda de la celda (x, y); x va de 0 a Cols.
        readonly bool[,] _wallLeft;
        readonly List<WallSegment> _walls = new List<WallSegment>();

        public string Name { get; }
        public int Cols { get; }
        public int Rows { get; }

        /// <summary>Borde en el que está la entrada.</summary>
        public Direction EntranceSide { get; }
        /// <summary>Celda a la que da la entrada.</summary>
        public Vector2Int EntranceCell { get; }
        /// <summary>Borde en el que está la salida.</summary>
        public Direction ExitSide { get; }
        /// <summary>Celda desde la que se sale.</summary>
        public Vector2Int ExitCell { get; }

        /// <summary>Paredes con los tramos colineales unidos.</summary>
        public IReadOnlyList<WallSegment> Walls => _walls;

        /// <summary>Rumbo inicial: hacia dentro desde el borde de entrada.</summary>
        public Direction StartHeading => EntranceSide.Opposite();

        /// <summary>Rumbo con el que se cruza la salida: hacia fuera.</summary>
        public Direction ExitHeading => ExitSide;

        /// <summary>Punto de partida: centro del hueco de entrada, sobre la línea del borde.</summary>
        public Vector2 StartPosition => GapCenter(EntranceSide, EntranceCell);

        /// <summary>Centro del hueco de salida, sobre la línea del borde.</summary>
        public Vector2 ExitPosition => GapCenter(ExitSide, ExitCell);

        /// <summary>Hay un corazón que recoger en este laberinto.</summary>
        public bool HasHeart { get; }

        /// <summary>Celda del corazón; solo tiene sentido si <see cref="HasHeart"/>.</summary>
        public Vector2Int HeartCell { get; }

        /// <summary>Centro de la celda del corazón.</summary>
        public Vector2 HeartPosition => new Vector2(HeartCell.x + 0.5f, HeartCell.y + 0.5f);

        /// <summary>
        /// Ruta de celdas de la entrada a la salida que pasa por el corazón, o null si no hay
        /// corazón. Suele ser más larga que la que devuelve <see cref="Solve"/>.
        /// </summary>
        public IReadOnlyList<Vector2Int> HeartRoute { get; }

        /// <summary>
        /// Crea un laberinto a partir de sus paredes. Los bordes deben llegar cerrados: el
        /// constructor abre el hueco de la entrada y el de la salida, sobre una copia.
        /// </summary>
        /// <param name="wallAbove">[fila, columna], con filas de 0 a rows: pared sobre la celda.</param>
        /// <param name="wallLeft">[fila, columna], con columnas de 0 a cols: pared a la izquierda de la celda.</param>
        /// <param name="entranceIndex">Columna (bordes Up y Down) o fila (Left y Right) de la entrada.</param>
        /// <param name="heartCell">Celda del corazón, si lo hay.</param>
        /// <param name="heartRoute">Ruta completa que pasa por el corazón.</param>
        public MazeData(string name, int cols, int rows, bool[,] wallAbove, bool[,] wallLeft,
            Direction entranceSide, int entranceIndex, Direction exitSide, int exitIndex,
            Vector2Int? heartCell = null, IReadOnlyList<Vector2Int> heartRoute = null)
        {
            Name = name;
            Cols = cols;
            Rows = rows;
            // Copias: quien llama puede seguir usando sus matrices para otro laberinto.
            _wallAbove = (bool[,])wallAbove.Clone();
            _wallLeft = (bool[,])wallLeft.Clone();
            HasHeart = heartCell.HasValue;
            HeartCell = heartCell ?? default;
            HeartRoute = heartCell.HasValue ? heartRoute : null;
            EntranceSide = entranceSide;
            ExitSide = exitSide;
            EntranceCell = BorderCell(entranceSide, entranceIndex);
            ExitCell = BorderCell(exitSide, exitIndex);
            if (entranceSide == exitSide && entranceIndex == exitIndex)
                throw new ArgumentException("La entrada y la salida no pueden compartir hueco.");

            OpenGap(entranceSide, EntranceCell);
            OpenGap(exitSide, ExitCell);
            BuildWalls();
        }

        Vector2Int BorderCell(Direction side, int index)
        {
            bool horizontalBorder = side == Direction.Up || side == Direction.Down;
            if (index < 0 || index >= (horizontalBorder ? Cols : Rows))
                throw new ArgumentOutOfRangeException(nameof(index), "El hueco queda fuera del borde.");

            switch (side)
            {
                case Direction.Up: return new Vector2Int(index, 0);
                case Direction.Down: return new Vector2Int(index, Rows - 1);
                case Direction.Left: return new Vector2Int(0, index);
                default: return new Vector2Int(Cols - 1, index);
            }
        }

        void OpenGap(Direction side, Vector2Int cell)
        {
            switch (side)
            {
                case Direction.Up: _wallAbove[0, cell.x] = false; break;
                case Direction.Down: _wallAbove[Rows, cell.x] = false; break;
                case Direction.Left: _wallLeft[cell.y, 0] = false; break;
                default: _wallLeft[cell.y, Cols] = false; break;
            }
        }

        Vector2 GapCenter(Direction side, Vector2Int cell)
        {
            switch (side)
            {
                case Direction.Up: return new Vector2(cell.x + 0.5f, 0f);
                case Direction.Down: return new Vector2(cell.x + 0.5f, Rows);
                case Direction.Left: return new Vector2(0f, cell.y + 0.5f);
                default: return new Vector2(Cols, cell.y + 0.5f);
            }
        }

        /// <summary>El punto ya cruzó la línea del borde por el hueco de salida.</summary>
        public bool HasExited(Vector2 point)
        {
            switch (ExitSide)
            {
                case Direction.Up: return point.y <= 0f && InSpan(point.x, ExitCell.x);
                case Direction.Down: return point.y >= Rows && InSpan(point.x, ExitCell.x);
                case Direction.Left: return point.x <= 0f && InSpan(point.y, ExitCell.y);
                default: return point.x >= Cols && InSpan(point.y, ExitCell.y);
            }
        }

        /// <summary>El punto está fuera del rectángulo del laberinto (la línea del borde cuenta como dentro).</summary>
        public bool IsOutside(Vector2 point)
        {
            return point.x < 0f || point.x > Cols || point.y < 0f || point.y > Rows;
        }

        static bool InSpan(float value, int index) => value > index && value < index + 1;

        /// <summary>
        /// Lee un laberinto en formato ASCII. Para C columnas y R filas son 2R+1 líneas de
        /// 3C+1 caracteres: las pares llevan '+' y por celda "--" (pared) o "  " (hueco);
        /// las impares llevan por celda '|' o ' ' seguido de dos espacios, y cierran con '|'.
        /// En este formato la entrada es el único hueco del borde superior y la salida el del
        /// inferior; los niveles del juego no pasan por aquí, los crea <see cref="LevelGenerator"/>.
        /// </summary>
        public static MazeData Parse(string text, string name = null)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new FormatException("El laberinto está vacío.");

            var lines = new List<string>();
            foreach (var raw in text.Replace("\r", string.Empty).Split('\n'))
            {
                if (raw.Trim().Length > 0)
                    lines.Add(raw);
            }

            if (lines.Count < 3 || lines.Count % 2 == 0)
                throw new FormatException("El laberinto debe tener un número impar de líneas (2 × filas + 1).");

            int rows = (lines.Count - 1) / 2;
            int width = lines[0].TrimEnd().Length;
            if (width < 4 || (width - 1) % 3 != 0)
                throw new FormatException("El ancho de línea debe ser 3 × columnas + 1.");
            int cols = (width - 1) / 3;

            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Length < width)
                    lines[i] = lines[i].PadRight(width);
            }

            var wallAbove = new bool[rows + 1, cols];
            var wallLeft = new bool[rows, cols + 1];

            for (int y = 0; y <= rows; y++)
            {
                for (int x = 0; x < cols; x++)
                    wallAbove[y, x] = lines[2 * y][3 * x + 1] != ' ';
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x <= cols; x++)
                    wallLeft[y, x] = lines[2 * y + 1][3 * x] != ' ';
            }

            int entrance = SingleGap(wallAbove, 0, cols, "superior");
            int exit = SingleGap(wallAbove, rows, cols, "inferior");

            for (int y = 0; y < rows; y++)
            {
                if (!wallLeft[y, 0] || !wallLeft[y, cols])
                    throw new FormatException("Los bordes laterales del laberinto deben estar cerrados.");
            }

            // El constructor abre los huecos; aquí ya vienen abiertos y solo se identifican.
            return new MazeData(name ?? "laberinto", cols, rows, wallAbove, wallLeft,
                Direction.Up, entrance, Direction.Down, exit);
        }

        static int SingleGap(bool[,] wallAbove, int row, int cols, string border)
        {
            int gap = -1;
            for (int x = 0; x < cols; x++)
            {
                if (wallAbove[row, x])
                    continue;
                if (gap >= 0)
                    throw new FormatException($"El borde {border} debe tener un único hueco.");
                gap = x;
            }

            if (gap < 0)
                throw new FormatException($"El borde {border} no tiene hueco.");
            return gap;
        }

        void BuildWalls()
        {
            for (int y = 0; y <= Rows; y++)
            {
                int start = -1;
                for (int x = 0; x <= Cols; x++)
                {
                    bool wall = x < Cols && _wallAbove[y, x];
                    if (wall && start < 0)
                        start = x;
                    if (!wall && start >= 0)
                    {
                        _walls.Add(new WallSegment(new Vector2(start, y), new Vector2(x, y)));
                        start = -1;
                    }
                }
            }

            for (int x = 0; x <= Cols; x++)
            {
                int start = -1;
                for (int y = 0; y <= Rows; y++)
                {
                    bool wall = y < Rows && _wallLeft[y, x];
                    if (wall && start < 0)
                        start = y;
                    if (!wall && start >= 0)
                    {
                        _walls.Add(new WallSegment(new Vector2(x, start), new Vector2(x, y)));
                        start = -1;
                    }
                }
            }
        }

        public bool InBounds(int x, int y) => x >= 0 && x < Cols && y >= 0 && y < Rows;

        /// <summary>Indica si desde la celda (x, y) se puede pasar a la vecina en esa dirección.</summary>
        public bool CanMove(int x, int y, Direction direction)
        {
            if (!InBounds(x, y))
                return false;

            switch (direction)
            {
                case Direction.Up: return y > 0 && !_wallAbove[y, x];
                case Direction.Down: return y < Rows - 1 && !_wallAbove[y + 1, x];
                case Direction.Left: return x > 0 && !_wallLeft[y, x];
                default: return x < Cols - 1 && !_wallLeft[y, x + 1];
            }
        }

        /// <summary>
        /// Ruta más corta de celdas desde la entrada hasta la salida, o null si no existe.
        /// </summary>
        public List<Vector2Int> Solve()
        {
            var start = EntranceCell;
            var goal = ExitCell;
            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (cell == goal)
                    break;

                for (int d = 0; d < 4; d++)
                {
                    var direction = (Direction)d;
                    if (!CanMove(cell.x, cell.y, direction))
                        continue;
                    var next = cell + direction.ToCellOffset();
                    if (previous.ContainsKey(next))
                        continue;
                    previous[next] = cell;
                    queue.Enqueue(next);
                }
            }

            if (!previous.ContainsKey(goal))
                return null;

            var path = new List<Vector2Int>();
            for (var cell = goal; ; cell = previous[cell])
            {
                path.Add(cell);
                if (cell == start)
                    break;
            }

            path.Reverse();
            return path;
        }
    }
}
