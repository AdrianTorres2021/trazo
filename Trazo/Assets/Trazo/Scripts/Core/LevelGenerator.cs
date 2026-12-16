using System.Collections.Generic;
using UnityEngine;

namespace Trazo.Core
{
    /// <summary>Lo que define la forma y la exigencia de un nivel.</summary>
    public sealed class LevelSpec
    {
        public int Cols;
        public int Rows;
        public Direction EntranceSide;
        public Direction ExitSide;

        /// <summary>Celdas rectas tras la de entrada antes de que la ruta exija el primer giro.</summary>
        public int MinStraightStart;
        public int MinTurns;
        /// <summary>Máximo de giros de la ruta por celda recorrida.</summary>
        public float MaxTurnRatio;
        /// <summary>Máximo de giros seguidos en celdas contiguas (los más difíciles de encadenar).</summary>
        public int MaxTurnsInARow;
        /// <summary>Longitud de la ruta como fracción del total de celdas.</summary>
        public float MinPathFraction;
        public float MaxPathFraction;
        /// <summary>Tope de celdas de la ruta, sea cual sea el tamaño del mapa.</summary>
        public int MaxPathCells = int.MaxValue;
        /// <summary>Probabilidad de que un pasillo siga recto al excavarlo: más alto, menos recodos.</summary>
        public float StraightBias;
        /// <summary>
        /// Probabilidad de seguir excavando desde una celda cualquiera en vez de la última.
        /// Con 0 salen pasillos largos y enroscados; al subir, más bifurcaciones y callejones cortos.
        /// </summary>
        public float Branching;

        public LevelSpec Clone() => (LevelSpec)MemberwiseClone();
    }

    /// <summary>
    /// Crea los laberintos. El número de nivel fija la exigencia (tamaño, giros, orientación) y
    /// la semilla, el laberinto concreto: cada partida usa una semilla nueva, así que el nivel 7
    /// de hoy no es el de mañana, pero dentro de una partida el mismo nivel no cambia y se puede
    /// reintentar. Subir por la pantalla es lo más fácil porque «izquierda» coincide con la
    /// izquierda del jugador; de lado cuesta más y bajar deja los controles en espejo.
    ///
    /// Garantías, que no dependen del azar:
    /// - La excavación produce un laberinto perfecto: todas las celdas quedan conectadas y entre
    ///   la entrada y la salida hay exactamente un camino.
    /// - Antes de devolver un laberinto, un piloto automático lo recorre con las reglas reales
    ///   de movimiento y choque; si no llega a la salida se descarta.
    /// - Si tras muchos intentos nada cumple las exigencias del nivel, se van aflojando por
    ///   etapas; la última acepta cualquier ruta, así que siempre se devuelve un laberinto.
    /// </summary>
    public static class LevelGenerator
    {
        const int AttemptsPerStage = 120;
        const int Stages = 3;

        // Margen mínimo entre la ruta más corta y la más larga que se aceptan en un nivel.
        const int MinPathWindow = 20;

        // El corazón: cuánto hay que apartarse de la ruta directa para alcanzarlo.
        const int MinDetourCells = 2;
        const int MinExtraCells = 2;
        const int MinHeartDistance = 4;

        public static LevelSpec SpecFor(int level, uint seed = 0u)
        {
            level = Mathf.Max(1, level);
            var rng = new Rng(Hash((uint)level, seed, 0x5EEDu));
            var spec = new LevelSpec();

            ChooseSides(level, ref rng, spec);
            ChooseSize(level, ref rng, spec);

            spec.MinStraightStart = level <= 10 ? 2 : 1;
            spec.MinTurns = level <= 3 ? 2 : level <= 10 ? 3 : 4;
            spec.MaxTurnRatio = level <= 5 ? 0.34f : level <= 15 ? 0.42f : level <= 30 ? 0.50f : 0.60f;
            spec.MaxTurnsInARow = level <= 5 ? 1 : level <= 15 ? 2 : level <= 30 ? 3 : int.MaxValue;
            spec.MinPathFraction = level <= 5 ? 0.28f : 0.32f;
            spec.MaxPathFraction = level <= 5 ? 0.60f : level <= 15 ? 0.70f : 0.85f;
            spec.StraightBias = level <= 5 ? 0.80f : level <= 15 ? 0.65f : level <= 30 ? 0.50f : 0.40f;

            // El estilo del laberinto varía de uno a otro: de pasillos largos a muy ramificado.
            // En los mapas grandes la ruta no crece con ellos: lo que crece es el laberinto de
            // alrededor, y con él lo que cuesta dar con el camino. Sin este tope, un intento
            // en el mapa más grande duraría más de un minuto a la velocidad de EASY.
            spec.MaxPathCells = 80;

            float maxBranching = level <= 5 ? 0.10f : level <= 15 ? 0.22f : level <= 40 ? 0.35f : 0.45f;
            spec.Branching = rng.Value() * maxBranching;
            return spec;
        }

        static void ChooseSides(int level, ref Rng rng, LevelSpec spec)
        {
            if (level <= 5)
            {
                // Primeros niveles: de abajo arriba, con los controles tal como se ven.
                spec.EntranceSide = Direction.Down;
                spec.ExitSide = Direction.Up;
                return;
            }

            if (level <= 10)
            {
                spec.EntranceSide = Direction.Down;
                spec.ExitSide = rng.Chance(0.5f) ? Direction.Up : RandomLateral(ref rng);
                return;
            }

            if (level <= 18)
            {
                spec.EntranceSide = rng.Chance(0.5f) ? Direction.Down : RandomLateral(ref rng);
                // Todavía sin salidas hacia abajo: terminar con los controles en espejo llega después.
                if (spec.EntranceSide == Direction.Down)
                    spec.ExitSide = rng.Chance(0.4f) ? Direction.Up : RandomLateral(ref rng);
                else
                    spec.ExitSide = rng.Chance(0.5f) ? Direction.Up : spec.EntranceSide.Opposite();
                return;
            }

            if (level <= 28)
            {
                float roll = rng.Value();
                spec.EntranceSide = roll < 0.35f ? Direction.Down : roll < 0.80f ? RandomLateral(ref rng) : Direction.Up;
            }
            else
            {
                spec.EntranceSide = (Direction)rng.Range(4);
            }

            // Cualquiera de los otros tres bordes.
            spec.ExitSide = (Direction)(((int)spec.EntranceSide + 1 + rng.Range(3)) % 4);
        }

        static Direction RandomLateral(ref Rng rng) => rng.Chance(0.5f) ? Direction.Left : Direction.Right;

        static void ChooseSize(int level, ref Rng rng, LevelSpec spec)
        {
            if (level <= 2) { spec.Cols = 5; spec.Rows = 5; }
            else if (level <= 5) { spec.Cols = 5; spec.Rows = 6; }
            else if (level <= 10) { spec.Cols = 6; spec.Rows = 7; }
            else if (level <= 16) { spec.Cols = rng.Chance(0.5f) ? 6 : 7; spec.Rows = 8; }
            else if (level <= 25) { spec.Cols = 7; spec.Rows = 9; }
            else if (level <= 40) { spec.Cols = 8; spec.Rows = rng.Chance(0.5f) ? 9 : 10; }
            else
            {
                ChooseLargeSize(level, ref rng, spec);
                return;
            }

            // Un hueco lateral necesita sitio para el lápiz o el rótulo de salida, y como el
            // mapa va siempre centrado ese sitio se deja a ambos lados; con menos columnas las
            // celdas no encogen.
            if (IsLateral(spec.EntranceSide) || IsLateral(spec.ExitSide))
                spec.Cols = Mathf.Min(spec.Cols, 6);
        }

        /// <summary>
        /// Del nivel 41 al 100 el mapa sigue creciendo, y a partir de ahí se queda en su tamaño
        /// máximo. Qué forma cabe depende de dónde estén los huecos: uno lateral quita sitio a
        /// lo ancho (para el lápiz o el rótulo, a ambos lados) y uno arriba o abajo, a lo alto.
        /// Los tamaños están elegidos para que la celda no baje de la del tramo 76–90, que es
        /// la más pequeña a la que el lápiz sigue viéndose bien: desde ahí el mapa crece
        /// ocupando los márgenes de la pantalla, no encogiendo.
        /// </summary>
        static void ChooseLargeSize(int level, ref Rng rng, LevelSpec spec)
        {
            int tier = level <= 55 ? 0 : level <= 75 ? 1 : level <= 90 ? 2 : level <= 100 ? 3 : 4;
            bool larger = rng.Chance(0.5f);
            int lateralGaps = (IsLateral(spec.EntranceSide) ? 1 : 0) + (IsLateral(spec.ExitSide) ? 1 : 0);

            if (lateralGaps == 0)
            {
                // Entrada y salida arriba o abajo: todo el ancho para el mapa.
                switch (tier)
                {
                    case 0: spec.Cols = 9; spec.Rows = larger ? 12 : 11; break;
                    case 1: spec.Cols = 10; spec.Rows = larger ? 13 : 12; break;
                    case 2: spec.Cols = larger ? 11 : 10; spec.Rows = 13; break;
                    case 3: spec.Cols = 11; spec.Rows = larger ? 14 : 13; break;
                    default: spec.Cols = 11; spec.Rows = 14; break;
                }
            }
            else if (lateralGaps == 1)
            {
                // Un hueco lateral y otro arriba o abajo: el caso con menos sitio.
                switch (tier)
                {
                    case 0: spec.Cols = 7; spec.Rows = larger ? 12 : 11; break;
                    case 1: spec.Cols = larger ? 8 : 7; spec.Rows = 13; break;
                    case 2: spec.Cols = 8; spec.Rows = larger ? 14 : 13; break;
                    default: spec.Cols = 8; spec.Rows = 14; break;
                }
            }
            else
            {
                // Los dos huecos a los lados: mapa estrecho, pero con toda la altura.
                switch (tier)
                {
                    case 0: spec.Cols = 7; spec.Rows = larger ? 13 : 12; break;
                    case 1: spec.Cols = larger ? 8 : 7; spec.Rows = 14; break;
                    case 2: spec.Cols = 8; spec.Rows = larger ? 15 : 14; break;
                    case 3: spec.Cols = 8; spec.Rows = larger ? 16 : 15; break;
                    default: spec.Cols = 8; spec.Rows = 16; break;
                }
            }
        }

        /// <summary>Mayor tamaño que puede tener un nivel, por muy alto que sea su número.</summary>
        public const int MaxCols = 11;
        public const int MaxRows = 16;

        /// <summary>Nivel a partir del cual los mapas ya no crecen más.</summary>
        public const int LastGrowingLevel = 100;

        static bool IsLateral(Direction side) => side == Direction.Left || side == Direction.Right;

        /// <summary>Laberinto del nivel indicado (1 en adelante) para esa semilla.</summary>
        /// <param name="withHeart">
        /// Añade un corazón que solo se alcanza por un desvío más largo que la ruta directa.
        /// </param>
        public static MazeData Generate(int level, uint seed = 0u, bool withHeart = false)
        {
            return Generate(level, seed, withHeart, out _);
        }

        /// <summary>
        /// Igual que <see cref="Generate(int, uint, bool)"/>, e informa de si hubo que aflojar
        /// las exigencias del nivel para encontrar un laberinto (lo vigilan las pruebas).
        /// </summary>
        public static MazeData Generate(int level, uint seed, bool withHeart, out bool relaxed)
        {
            level = Mathf.Max(1, level);
            var baseSpec = SpecFor(level, seed);
            string name = $"nivel {level}";
            var candidates = new List<Candidate>();
            relaxed = true;

            for (int attempt = 0; attempt < AttemptsPerStage * Stages; attempt++)
            {
                int stage = attempt / AttemptsPerStage;
                bool lastStage = stage == Stages - 1;
                var spec = Relax(baseSpec, stage);
                var rng = new Rng(Hash((uint)level, seed, (uint)attempt + 1u));
                Carve(spec, ref rng, out bool[,] wallAbove, out bool[,] wallLeft);

                candidates.Clear();
                CollectCandidates(spec, wallAbove, wallLeft, !lastStage, candidates);
                if (candidates.Count == 0)
                    continue;

                // Se prueban las candidatas empezando por una al azar.
                int first = rng.Range(candidates.Count);
                for (int k = 0; k < candidates.Count; k++)
                {
                    var pick = candidates[(first + k) % candidates.Count];
                    var maze = withHeart
                        ? BuildWithHeart(name, spec, wallAbove, wallLeft, pick, ref rng, lastStage)
                        : new MazeData(name, spec.Cols, spec.Rows, wallAbove, wallLeft,
                            spec.EntranceSide, pick.Entrance, spec.ExitSide, pick.Exit);
                    if (maze == null || !IsPlayable(maze))
                        continue;

                    relaxed = stage > 0;
                    return maze;
                }
            }

            // Sin candidatas ni con las exigencias mínimas (no debería ocurrir): la ruta más larga.
            {
                var rng = new Rng(Hash((uint)level, seed, 0xFA11BACCu));
                Carve(baseSpec, ref rng, out bool[,] wallAbove, out bool[,] wallLeft);
                var longest = LongestRoute(baseSpec, wallAbove, wallLeft);
                return new MazeData(name, baseSpec.Cols, baseSpec.Rows, wallAbove, wallLeft,
                    baseSpec.EntranceSide, longest.Entrance, baseSpec.ExitSide, longest.Exit);
            }
        }

        /// <summary>El laberinto se puede completar de verdad, y el corazón se puede recoger.</summary>
        static bool IsPlayable(MazeData maze)
        {
            if (!RouteRunner.CanComplete(maze, maze.Solve(), false))
                return false;
            return !maze.HasHeart || RouteRunner.CanComplete(maze, maze.HeartRoute, true);
        }

        static LevelSpec Relax(LevelSpec spec, int stage)
        {
            if (stage == 0)
                return spec;

            var relaxed = spec.Clone();
            if (stage == 1)
            {
                relaxed.MaxTurnRatio += 0.10f;
                if (relaxed.MaxTurnsInARow < int.MaxValue)
                    relaxed.MaxTurnsInARow++;
                relaxed.MinPathFraction *= 0.8f;
                relaxed.MaxPathFraction = 1f;
                relaxed.MaxPathCells = int.MaxValue;
            }
            else
            {
                relaxed.MaxTurnRatio = 1f;
                relaxed.MaxTurnsInARow = int.MaxValue;
                relaxed.MinTurns = 1;
                relaxed.MinStraightStart = 1;
                relaxed.MinPathFraction = 0.15f;
                relaxed.MaxPathFraction = 1f;
                relaxed.MaxPathCells = int.MaxValue;
            }

            return relaxed;
        }

        // ---------------------------------------------------------------- excavación

        /// <summary>
        /// Laberinto perfecto (un único camino entre dos celdas cualesquiera) excavado con el
        /// algoritmo «growing tree»: se parte de una celda y se va abriendo paso a vecinas sin
        /// visitar hasta cubrir toda la cuadrícula, de modo que nunca quedan zonas aisladas.
        /// Seguir casi siempre desde la última celda da pasillos largos; volver a una anterior
        /// (<see cref="LevelSpec.Branching"/>) crea bifurcaciones.
        /// </summary>
        static void Carve(LevelSpec spec, ref Rng rng, out bool[,] wallAbove, out bool[,] wallLeft)
        {
            int cols = spec.Cols;
            int rows = spec.Rows;
            wallAbove = new bool[rows + 1, cols];
            wallLeft = new bool[rows, cols + 1];
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x < cols; x++)
                    wallAbove[y, x] = true;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x <= cols; x++)
                    wallLeft[y, x] = true;

            var visited = new bool[rows, cols];
            var cells = new List<Vector2Int>(cols * rows);
            var arrivedBy = new List<int>(cols * rows);
            var options = new List<int>(4);

            var first = new Vector2Int(rng.Range(cols), rng.Range(rows));
            visited[first.y, first.x] = true;
            cells.Add(first);
            arrivedBy.Add(-1);

            while (cells.Count > 0)
            {
                int index = cells.Count > 1 && rng.Chance(spec.Branching)
                    ? rng.Range(cells.Count)
                    : cells.Count - 1;
                var cell = cells[index];
                int last = arrivedBy[index];

                options.Clear();
                for (int d = 0; d < 4; d++)
                {
                    var next = cell + ((Direction)d).ToCellOffset();
                    if (next.x >= 0 && next.x < cols && next.y >= 0 && next.y < rows && !visited[next.y, next.x])
                        options.Add(d);
                }

                if (options.Count == 0)
                {
                    cells.RemoveAt(index);
                    arrivedBy.RemoveAt(index);
                    continue;
                }

                int chosen = options.Contains(last) && rng.Chance(spec.StraightBias)
                    ? last
                    : options[rng.Range(options.Count)];

                var target = cell + ((Direction)chosen).ToCellOffset();
                SetWall(wallAbove, wallLeft, cell, (Direction)chosen, false);
                visited[target.y, target.x] = true;
                cells.Add(target);
                arrivedBy.Add(chosen);
            }
        }

        static void SetWall(bool[,] wallAbove, bool[,] wallLeft, Vector2Int cell, Direction side, bool closed)
        {
            switch (side)
            {
                case Direction.Up: wallAbove[cell.y, cell.x] = closed; break;
                case Direction.Down: wallAbove[cell.y + 1, cell.x] = closed; break;
                case Direction.Left: wallLeft[cell.y, cell.x] = closed; break;
                default: wallLeft[cell.y, cell.x + 1] = closed; break;
            }
        }

        // ---------------------------------------------------------------- elección de entrada y salida

        struct Candidate
        {
            public int Entrance;
            public int Exit;
            public int Length;
        }

        static int BorderLength(LevelSpec spec, Direction side) => IsLateral(side) ? spec.Rows : spec.Cols;

        static Vector2Int BorderCell(LevelSpec spec, Direction side, int index)
        {
            switch (side)
            {
                case Direction.Up: return new Vector2Int(index, 0);
                case Direction.Down: return new Vector2Int(index, spec.Rows - 1);
                case Direction.Left: return new Vector2Int(0, index);
                default: return new Vector2Int(spec.Cols - 1, index);
            }
        }

        static bool InBounds(LevelSpec spec, Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < spec.Cols && cell.y >= 0 && cell.y < spec.Rows;
        }

        static bool Open(bool[,] wallAbove, bool[,] wallLeft, int cols, int rows, Vector2Int cell, Direction d)
        {
            switch (d)
            {
                case Direction.Up: return cell.y > 0 && !wallAbove[cell.y, cell.x];
                case Direction.Down: return cell.y < rows - 1 && !wallAbove[cell.y + 1, cell.x];
                case Direction.Left: return cell.x > 0 && !wallLeft[cell.y, cell.x];
                default: return cell.x < cols - 1 && !wallLeft[cell.y, cell.x + 1];
            }
        }

        /// <summary>
        /// Para cada celda, la dirección por la que se llegó a ella desde <paramref name="from"/>
        /// (-1 en el origen). En un laberinto perfecto eso define la única ruta.
        /// </summary>
        static int[,] Flood(LevelSpec spec, bool[,] wallAbove, bool[,] wallLeft, Vector2Int from)
        {
            var arrived = new int[spec.Rows, spec.Cols];
            for (int y = 0; y < spec.Rows; y++)
                for (int x = 0; x < spec.Cols; x++)
                    arrived[y, x] = -2;

            arrived[from.y, from.x] = -1;
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    if (!Open(wallAbove, wallLeft, spec.Cols, spec.Rows, cell, (Direction)d))
                        continue;
                    var next = cell + ((Direction)d).ToCellOffset();
                    if (arrived[next.y, next.x] != -2)
                        continue;
                    arrived[next.y, next.x] = d;
                    queue.Enqueue(next);
                }
            }

            return arrived;
        }

        /// <summary>Celdas desde el origen de <paramref name="arrived"/> hasta <paramref name="to"/>.</summary>
        static List<Vector2Int> PathTo(int[,] arrived, Vector2Int to)
        {
            var path = new List<Vector2Int>();
            var cell = to;
            while (true)
            {
                path.Add(cell);
                int d = arrived[cell.y, cell.x];
                if (d < 0)
                    break;
                cell -= ((Direction)d).ToCellOffset();
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// Rumbos de una ruta de celdas: el de entrada, cada paso entre celdas y el de salida.
        /// Tiene una entrada más que celdas la ruta; hay giro en la celda i si cambian i e i+1.
        /// </summary>
        static void Headings(LevelSpec spec, List<Vector2Int> route, List<Direction> headings)
        {
            headings.Clear();
            headings.Add(spec.EntranceSide.Opposite());
            for (int i = 0; i + 1 < route.Count; i++)
                headings.Add(DirectionOf(route[i + 1] - route[i]));
            headings.Add(spec.ExitSide);
        }

        static Direction DirectionOf(Vector2Int step)
        {
            if (step.y < 0) return Direction.Up;
            if (step.y > 0) return Direction.Down;
            return step.x < 0 ? Direction.Left : Direction.Right;
        }

        struct RouteShape
        {
            public int Length;
            public int Turns;
            public int LongestTurnRun;
            public int StraightStart;
            public bool Reversal;
            public bool StraightArrival;
        }

        static RouteShape Measure(List<Direction> headings)
        {
            var shape = new RouteShape { Length = headings.Count - 1 };
            int run = 0;
            bool counting = true;
            for (int i = 0; i < shape.Length; i++)
            {
                bool turn = headings[i] != headings[i + 1];
                // Una media vuelta dentro de una celda no se puede trazar.
                if (turn && headings[i + 1] == headings[i].Opposite())
                    shape.Reversal = true;

                if (turn)
                {
                    shape.Turns++;
                    run++;
                    shape.LongestTurnRun = Mathf.Max(shape.LongestTurnRun, run);
                    counting = false;
                }
                else
                {
                    run = 0;
                    if (counting)
                        shape.StraightStart++;
                }
            }

            // Llegar a la salida ya enfilado, sin un giro de última hora en su celda.
            shape.StraightArrival = headings[shape.Length - 1] == headings[shape.Length];
            return shape;
        }

        static void CollectCandidates(LevelSpec spec, bool[,] wallAbove, bool[,] wallLeft,
            bool straightArrival, List<Candidate> candidates)
        {
            int total = spec.Cols * spec.Rows;
            var headings = new List<Direction>();

            for (int e = 0; e < BorderLength(spec, spec.EntranceSide); e++)
            {
                var arrived = Flood(spec, wallAbove, wallLeft, BorderCell(spec, spec.EntranceSide, e));
                for (int x = 0; x < BorderLength(spec, spec.ExitSide); x++)
                {
                    Headings(spec, PathTo(arrived, BorderCell(spec, spec.ExitSide, x)), headings);
                    var shape = Measure(headings);

                    int longest = Mathf.FloorToInt(spec.MaxPathFraction * total);
                    int shortest = Mathf.CeilToInt(spec.MinPathFraction * total);
                    if (spec.MaxPathCells < longest)
                    {
                        // Con el tope de celdas en vigor, el mínimo no puede quedar pegado a él.
                        longest = spec.MaxPathCells;
                        shortest = Mathf.Min(shortest, longest - MinPathWindow);
                    }

                    if (shape.Length < shortest || shape.Length > longest)
                        continue;
                    if (shape.Reversal || (straightArrival && !shape.StraightArrival))
                        continue;
                    if (shape.StraightStart < spec.MinStraightStart || shape.Turns < spec.MinTurns)
                        continue;
                    if (shape.Turns > spec.MaxTurnRatio * shape.Length || shape.LongestTurnRun > spec.MaxTurnsInARow)
                        continue;

                    candidates.Add(new Candidate { Entrance = e, Exit = x, Length = shape.Length });
                }
            }
        }

        static Candidate LongestRoute(LevelSpec spec, bool[,] wallAbove, bool[,] wallLeft)
        {
            var best = new Candidate { Entrance = 0, Exit = BorderLength(spec, spec.ExitSide) - 1, Length = -1 };
            for (int e = 0; e < BorderLength(spec, spec.EntranceSide); e++)
            {
                var arrived = Flood(spec, wallAbove, wallLeft, BorderCell(spec, spec.EntranceSide, e));
                for (int x = 0; x < BorderLength(spec, spec.ExitSide); x++)
                {
                    int length = PathTo(arrived, BorderCell(spec, spec.ExitSide, x)).Count;
                    if (length > best.Length)
                        best = new Candidate { Entrance = e, Exit = x, Length = length };
                }
            }

            return best;
        }

        // ---------------------------------------------------------------- corazón

        struct Detour
        {
            public Vector2Int DoorCell;
            public Direction DoorSide;
            public Vector2Int Heart;
            public List<Vector2Int> Route;
            public bool Gentle;
        }

        /// <summary>
        /// Coloca un corazón que suponga un reto. Como no se puede cruzar el propio trazo, de un
        /// callejón sin salida no se vuelve: el corazón solo sirve si hay una ruta completa de
        /// la entrada a la salida que pase por él. Se consigue abriendo una única pared entre un
        /// ramal lateral y la ruta directa, lo que crea una segunda ruta más larga; el corazón va
        /// en mitad de ese desvío. El jugador elige durante la cuenta atrás: camino corto o
        /// camino largo con premio.
        /// </summary>
        static MazeData BuildWithHeart(string name, LevelSpec spec, bool[,] wallAbove, bool[,] wallLeft,
            Candidate pick, ref Rng rng, bool acceptFallback)
        {
            var entranceCell = BorderCell(spec, spec.EntranceSide, pick.Entrance);
            var exitCell = BorderCell(spec, spec.ExitSide, pick.Exit);
            var arrived = Flood(spec, wallAbove, wallLeft, entranceCell);
            var path = PathTo(arrived, exitCell);

            var detours = FindDetours(spec, wallAbove, wallLeft, arrived, path);
            if (detours.Count > 0)
            {
                // Mejor un desvío acorde al nivel; si no hay, uno más exigente: el corazón es
                // opcional y tiene que costar, la ruta directa sigue cumpliendo las reglas.
                var gentle = detours.FindAll(d => d.Gentle);
                var pool = gentle.Count > 0 ? gentle : detours;
                var detour = pool[rng.Range(pool.Count)];
                // La puerta se abre en una copia: si el laberinto se descarta, las paredes
                // originales siguen intactas para la siguiente candidata.
                var above = (bool[,])wallAbove.Clone();
                var left = (bool[,])wallLeft.Clone();
                SetWall(above, left, detour.DoorCell, detour.DoorSide, false);
                return new MazeData(name, spec.Cols, spec.Rows, above, left,
                    spec.EntranceSide, pick.Entrance, spec.ExitSide, pick.Exit, detour.Heart, detour.Route);
            }

            if (!acceptFallback || path.Count < MinHeartDistance + 2)
                return null;

            // Último recurso: sin desvío posible, el corazón va sobre la propia ruta, lejos de la entrada.
            var onRoute = path[Mathf.Min(path.Count - 2, Mathf.Max(MinHeartDistance, path.Count * 2 / 3))];
            return new MazeData(name, spec.Cols, spec.Rows, wallAbove, wallLeft,
                spec.EntranceSide, pick.Entrance, spec.ExitSide, pick.Exit, onRoute, path);
        }

        static List<Detour> FindDetours(LevelSpec spec, bool[,] wallAbove, bool[,] wallLeft,
            int[,] arrived, List<Vector2Int> path)
        {
            var detours = new List<Detour>();

            var pathIndex = new int[spec.Rows, spec.Cols];
            for (int y = 0; y < spec.Rows; y++)
                for (int x = 0; x < spec.Cols; x++)
                    pathIndex[y, x] = -1;
            for (int i = 0; i < path.Count; i++)
                pathIndex[path[i].y, path[i].x] = i;

            var headings = new List<Direction>();
            Headings(spec, path, headings);
            var direct = Measure(headings);

            // headings ya no hace falta para la ruta directa: se reutiliza al medir cada desvío.
            var branch = new List<Vector2Int>();
            for (int y = 0; y < spec.Rows; y++)
            {
                for (int x = 0; x < spec.Cols; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (pathIndex[y, x] >= 0)
                        continue;

                    // Ramal desde esta celda hasta la ruta directa: la propia celda primero.
                    branch.Clear();
                    var walk = cell;
                    while (pathIndex[walk.y, walk.x] < 0)
                    {
                        branch.Add(walk);
                        walk -= ((Direction)arrived[walk.y, walk.x]).ToCellOffset();
                    }

                    int leave = pathIndex[walk.y, walk.x];
                    if (branch.Count < MinDetourCells)
                        continue;

                    for (int d = 0; d < 4; d++)
                    {
                        var side = (Direction)d;
                        var neighbour = cell + side.ToCellOffset();
                        if (!InBounds(spec, neighbour) || Open(wallAbove, wallLeft, spec.Cols, spec.Rows, cell, side))
                            continue;
                        int rejoin = pathIndex[neighbour.y, neighbour.x];
                        // Tiene que volver a la ruta en otra celda; si no, la pisaría dos veces.
                        if (rejoin < 0 || rejoin == leave)
                            continue;

                        var route = BuildDetourRoute(path, branch, leave, rejoin);
                        if (!IsWorthyDetour(spec, route, direct, Mathf.Min(leave, rejoin), headings, out bool gentle))
                            continue;

                        // El corazón, en mitad del desvío: lejos de donde se deja y se retoma la ruta.
                        int first = Mathf.Min(leave, rejoin) + 1;
                        var heart = route[first + branch.Count / 2];
                        int heartDistance = first + branch.Count / 2;
                        if (heartDistance < MinHeartDistance)
                            continue;

                        detours.Add(new Detour
                        {
                            DoorCell = cell, DoorSide = side, Heart = heart, Route = route, Gentle = gentle,
                        });
                    }
                }
            }

            return detours;
        }

        /// <summary>
        /// Ruta alternativa: la directa hasta donde se deja, el ramal y la directa desde donde
        /// se retoma. <paramref name="branch"/> va de la celda de la puerta hacia la ruta.
        /// </summary>
        static List<Vector2Int> BuildDetourRoute(List<Vector2Int> path, List<Vector2Int> branch, int leave, int rejoin)
        {
            var route = new List<Vector2Int>(path.Count + branch.Count);
            if (leave < rejoin)
            {
                // Se sale por el ramal y se vuelve por la puerta nueva.
                for (int i = 0; i <= leave; i++) route.Add(path[i]);
                for (int i = branch.Count - 1; i >= 0; i--) route.Add(branch[i]);
                for (int i = rejoin; i < path.Count; i++) route.Add(path[i]);
            }
            else
            {
                // Se entra por la puerta nueva y se vuelve por el ramal.
                for (int i = 0; i <= rejoin; i++) route.Add(path[i]);
                for (int i = 0; i < branch.Count; i++) route.Add(branch[i]);
                for (int i = leave; i < path.Count; i++) route.Add(path[i]);
            }

            return route;
        }

        /// <param name="gentle">El desvío no pide más giros encadenados de los que el nivel admite.</param>
        static bool IsWorthyDetour(LevelSpec spec, List<Vector2Int> route, RouteShape direct, int leaveIndex,
            List<Direction> scratch, out bool gentle)
        {
            Headings(spec, route, scratch);
            var shape = Measure(scratch);
            gentle = false;

            if (shape.Reversal || !shape.StraightArrival)
                return false;
            // El arranque recto de la ruta directa se respeta: el desvío empieza después.
            if (leaveIndex < spec.MinStraightStart || shape.StraightStart < spec.MinStraightStart)
                return false;
            // Tiene que costar más que ir directo: más largo y con más giros...
            if (shape.Length < direct.Length + MinExtraCells || shape.Turns <= direct.Turns)
                return false;
            // ...y, a ser posible, sin pasarse de lo que el nivel puede pedir.
            int maxRun = spec.MaxTurnsInARow == int.MaxValue ? int.MaxValue : spec.MaxTurnsInARow + 1;
            gentle = shape.LongestTurnRun <= maxRun && shape.Turns <= (spec.MaxTurnRatio + 0.15f) * shape.Length;
            return true;
        }

        // ---------------------------------------------------------------- azar reproducible

        static uint Hash(uint a, uint b, uint c)
        {
            unchecked
            {
                uint h = a * 0x9E3779B1u;
                h = (h ^ (h >> 15)) * 0x85EBCA77u + b;
                h = (h ^ (h >> 13)) * 0xC2B2AE3Du + c;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h == 0u ? 1u : h;
            }
        }

        /// <summary>
        /// Generador propio (xorshift32) en lugar de System.Random o UnityEngine.Random: su
        /// secuencia no depende de la versión de Unity ni de la plataforma, así que la misma
        /// semilla da el mismo laberinto en cualquier dispositivo y las pruebas son repetibles.
        /// </summary>
        struct Rng
        {
            uint _state;

            public Rng(uint seed)
            {
                _state = seed == 0u ? 0x9E3779B9u : seed;
            }

            uint Next()
            {
                unchecked
                {
                    _state ^= _state << 13;
                    _state ^= _state >> 17;
                    _state ^= _state << 5;
                    return _state;
                }
            }

            /// <summary>Entero en [0, count).</summary>
            public int Range(int count) => (int)(Next() % (uint)count);

            /// <summary>Real en [0, 1).</summary>
            public float Value() => (Next() >> 8) / 16777216f;

            public bool Chance(float probability) => Value() < probability;
        }
    }
}
