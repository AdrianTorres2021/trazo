using System.Collections.Generic;
using NUnit.Framework;
using Trazo.Core;
using UnityEngine;

namespace Trazo.Tests
{
    /// <summary>
    /// El generador se prueba con muchas semillas a la vez: cada partida usa una distinta, así
    /// que lo que hay que garantizar no es un laberinto concreto, sino que cualquiera que salga
    /// sea válido.
    /// </summary>
    public class LevelGeneratorTests
    {
        // Hasta pasado el nivel 95, donde los mapas alcanzan su tamaño máximo.
        const int LevelsToCheck = 110;
        static readonly uint[] Seeds = { 0u, 7u, 12345u, 0xDEADBEEFu };

        struct Case
        {
            public int Level;
            public uint Seed;
            public bool Heart;
            public override string ToString() => $"nivel {Level}, semilla {Seed}, corazón {Heart}";
        }

        static IEnumerable<Case> Cases(bool? heart = null)
        {
            for (int level = 1; level <= LevelsToCheck; level++)
            {
                foreach (uint seed in Seeds)
                {
                    if (heart != true)
                        yield return new Case { Level = level, Seed = seed, Heart = false };
                    if (heart != false)
                        yield return new Case { Level = level, Seed = seed, Heart = true };
                }
            }
        }

        static MazeData Make(Case c) => LevelGenerator.Generate(c.Level, c.Seed, c.Heart);

        static string Describe(MazeData maze)
        {
            var text = new System.Text.StringBuilder();
            text.Append(maze.Cols).Append('x').Append(maze.Rows).Append(maze.EntranceCell).Append(maze.ExitCell);
            if (maze.HasHeart)
                text.Append('h').Append(maze.HeartCell);
            foreach (var wall in maze.Walls)
                text.Append(wall.A).Append(wall.B);
            return text.ToString();
        }

        [Test]
        public void TheSameLevelAndSeedAlwaysGiveTheSameMaze()
        {
            // Dentro de una partida, reintentar un nivel tiene que devolver el mismo laberinto.
            foreach (var c in Cases())
                Assert.AreEqual(Describe(Make(c)), Describe(Make(c)), c.ToString());
        }

        [Test]
        public void EveryGameGetsDifferentMazes()
        {
            // Otra semilla (otra partida), otro laberinto, también en el mismo nivel.
            for (int level = 1; level <= LevelsToCheck; level++)
            {
                var seen = new HashSet<string>();
                for (uint seed = 100u; seed < 120u; seed++)
                    seen.Add(Describe(LevelGenerator.Generate(level, seed)));
                Assert.GreaterOrEqual(seen.Count, 19, $"nivel {level}: se repiten laberintos entre partidas");
            }
        }

        [Test]
        public void ConsecutiveLevelsAreDifferentMazes()
        {
            foreach (uint seed in Seeds)
                for (int level = 1; level < LevelsToCheck; level++)
                    Assert.AreNotEqual(Describe(LevelGenerator.Generate(level, seed)),
                        Describe(LevelGenerator.Generate(level + 1, seed)), $"niveles {level} y {level + 1}, semilla {seed}");
        }

        [Test]
        public void EveryLevelMeetsItsOwnRulesWithoutRelaxingThem()
        {
            var failures = new List<string>();
            int total = 0;
            foreach (var c in Cases())
            {
                total++;
                LevelGenerator.Generate(c.Level, c.Seed, c.Heart, out bool relaxed);
                if (relaxed)
                    failures.Add(c.ToString());
            }

            Assert.IsEmpty(failures, $"hubo que aflojar las exigencias en {failures.Count} de {total}: " +
                                     string.Join("; ", failures.GetRange(0, Mathf.Min(12, failures.Count))));
        }

        [Test]
        public void EveryCellIsReachable()
        {
            // Ninguna zona aislada: desde la entrada se llega a todas las celdas.
            foreach (var c in Cases())
            {
                var maze = Make(c);
                var seen = new HashSet<Vector2Int> { maze.EntranceCell };
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(maze.EntranceCell);
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    for (int d = 0; d < 4; d++)
                    {
                        if (!maze.CanMove(cell.x, cell.y, (Direction)d))
                            continue;
                        var next = cell + ((Direction)d).ToCellOffset();
                        if (seen.Add(next))
                            queue.Enqueue(next);
                    }
                }

                Assert.AreEqual(maze.Cols * maze.Rows, seen.Count, c.ToString());
            }
        }

        [Test]
        public void EveryLevelHasARouteFromEntranceToExit()
        {
            foreach (var c in Cases())
            {
                var maze = Make(c);
                var path = maze.Solve();
                Assert.IsNotNull(path, $"{c} no tiene solución");
                Assert.AreEqual(maze.EntranceCell, path[0], c.ToString());
                Assert.AreEqual(maze.ExitCell, path[path.Count - 1], c.ToString());
                Assert.AreNotEqual(maze.EntranceSide, maze.ExitSide, c.ToString());
            }
        }

        /// <summary>
        /// La ruta debe poder recorrerse con las reglas reales: avance continuo, giros de 90°
        /// y choque con paredes o con el propio trazo. Un piloto automático sigue la solución
        /// por el centro de los pasillos y tiene que salir sin chocar.
        /// </summary>
        [Test]
        public void EveryLevelCanBeCompletedWithTheRealControls()
        {
            foreach (var c in Cases())
            {
                var maze = Make(c);
                Assert.IsTrue(RouteRunner.CanComplete(maze, maze.Solve(), false), c.ToString());
            }
        }

        [Test]
        public void EveryLevelStartsWithAStraightRun()
        {
            // Tras la cuenta regresiva no debe hacer falta girar de inmediato.
            foreach (var c in Cases())
            {
                var maze = Make(c);
                var path = maze.Solve();
                var step = maze.StartHeading.ToCellOffset();
                Assert.AreEqual(maze.EntranceCell + step, path[1], c.ToString());
                if (c.Level <= 10)
                    Assert.AreEqual(maze.EntranceCell + step * 2, path[2], c.ToString());
            }
        }

        [Test]
        public void TheFirstLevelsGoFromTheBottomToTheTop()
        {
            // Subiendo, «izquierda» es la izquierda de la pantalla: es la orientación más fácil.
            foreach (uint seed in Seeds)
            {
                for (int level = 1; level <= 5; level++)
                {
                    var maze = LevelGenerator.Generate(level, seed);
                    Assert.AreEqual(Direction.Down, maze.EntranceSide, maze.Name);
                    Assert.AreEqual(Direction.Up, maze.ExitSide, maze.Name);
                    Assert.AreEqual(Direction.Up, maze.StartHeading, maze.Name);
                }

                for (int level = 6; level <= 10; level++)
                    Assert.AreEqual(Direction.Down, LevelGenerator.SpecFor(level, seed).EntranceSide, $"nivel {level}");
            }
        }

        [Test]
        public void LaterLevelsUseEverySide()
        {
            var entrances = new HashSet<Direction>();
            var exits = new HashSet<Direction>();
            for (int level = 29; level <= LevelsToCheck; level++)
            {
                foreach (uint seed in Seeds)
                {
                    var spec = LevelGenerator.SpecFor(level, seed);
                    entrances.Add(spec.EntranceSide);
                    exits.Add(spec.ExitSide);
                }
            }

            Assert.AreEqual(4, entrances.Count, "entradas");
            Assert.AreEqual(4, exits.Count, "salidas");
        }

        static float AverageCells(int fromLevel, int toLevel)
        {
            float sum = 0f;
            int count = 0;
            for (int level = fromLevel; level <= toLevel; level++)
            {
                for (uint seed = 0u; seed < 40u; seed++)
                {
                    var spec = LevelGenerator.SpecFor(level, seed);
                    sum += spec.Cols * spec.Rows;
                    count++;
                }
            }

            return sum / count;
        }

        [Test]
        public void MapsKeepGrowingUntilLevelOneHundred()
        {
            // Sin meseta en el nivel 41: cada tramo es, de media, más grande que el anterior.
            float[] tiers =
            {
                AverageCells(1, 5), AverageCells(6, 10), AverageCells(17, 25), AverageCells(31, 40),
                AverageCells(45, 55), AverageCells(60, 75), AverageCells(80, 90), AverageCells(93, 100),
                AverageCells(101, 130),
            };
            for (int i = 1; i < tiers.Length; i++)
                Assert.Greater(tiers[i], tiers[i - 1], $"el tramo {i} no es mayor que el anterior");

            // Pasado el nivel 100 ya no crecen más.
            Assert.AreEqual(AverageCells(101, 130), AverageCells(400, 430), 4f);
            for (uint seed = 0u; seed < 40u; seed++)
            {
                var top = LevelGenerator.SpecFor(LevelGenerator.LastGrowingLevel + 1, seed);
                var later = LevelGenerator.SpecFor(900, seed);
                if (top.EntranceSide == later.EntranceSide && top.ExitSide == later.ExitSide)
                    Assert.AreEqual(top.Cols * top.Rows, later.Cols * later.Rows, $"semilla {seed}");
            }
        }

        // Área de juego de referencia, en unidades del panel: la de un teléfono actual de
        // pantalla alargada (1080 x 2340), descontadas la cabecera y las flechas.
        const float ReferenceWidth = 348f;
        const float ReferenceHeight = 565f;

        static float CellOf(LevelSpec spec)
        {
            return Trazo.UI.MazeLayout.CellSize(spec.Cols, spec.Rows, spec.EntranceSide, spec.ExitSide,
                ReferenceWidth, ReferenceHeight);
        }

        [Test]
        public void EveryMapFitsTheScreenWithReadableCells()
        {
            for (int level = 1; level <= 400; level++)
            {
                foreach (uint seed in Seeds)
                {
                    var spec = LevelGenerator.SpecFor(level, seed);
                    Assert.LessOrEqual(spec.Cols, LevelGenerator.MaxCols, $"nivel {level}");
                    Assert.LessOrEqual(spec.Rows, LevelGenerator.MaxRows, $"nivel {level}");

                    // Hasta el nivel 40 las celdas son las de siempre; después encogen, pero no
                    // por debajo de lo que todavía se ve y se juega bien.
                    float cell = CellOf(spec);
                    Assert.GreaterOrEqual(cell, level <= 40 ? 42f : 32.5f,
                        $"nivel {level}, semilla {seed}: {spec.Cols}x{spec.Rows} deja celdas de {cell:0.0}");
                }
            }
        }

        static float SmallestCell(int fromLevel, int toLevel)
        {
            float smallest = float.MaxValue;
            for (int level = fromLevel; level <= toLevel; level++)
                for (uint seed = 0u; seed < 60u; seed++)
                    smallest = Mathf.Min(smallest, CellOf(LevelGenerator.SpecFor(level, seed)));
            return smallest;
        }

        [Test]
        public void ThePencilStopsShrinkingAtLevelEighty()
        {
            // Del nivel 80 en adelante el mapa crece ocupando los márgenes, no encogiendo: la
            // celda más pequeña (y con ella el lápiz) es la misma que en el tramo 76-90.
            float atEighty = SmallestCell(76, 90);
            Assert.GreaterOrEqual(SmallestCell(91, 100), atEighty - 0.01f, "niveles 91 a 100");
            Assert.GreaterOrEqual(SmallestCell(101, 300), atEighty - 0.01f, "nivel 101 en adelante");
        }

        [Test]
        public void WideMapsSpillIntoTheSideMarginsOnlyAsMuchAsNeeded()
        {
            const float height = 2000f;   // sin límite de altura, para aislar el ancho
            float Cell(int cols) => Trazo.UI.MazeLayout.CellSize(cols, 5, Direction.Down, Direction.Up, ReferenceWidth, height);

            // Hasta 8 columnas el mapa no sale del ancho de la cabecera.
            Assert.AreEqual(ReferenceWidth / 8f, Cell(8), 0.01f);
            Assert.LessOrEqual(Cell(7) * 7f, ReferenceWidth + 0.01f);
            // Con más columnas se ensancha hacia los márgenes, sin llegar al borde de la pantalla.
            Assert.Greater(Cell(11) * 11f, ReferenceWidth);
            Assert.LessOrEqual(Cell(11) * 11f, ReferenceWidth + 2f * Trazo.UI.MazeLayout.SideOverflow + 0.01f);
            // Y gracias a eso las celdas encogen menos que si todo tuviera que caber dentro.
            Assert.Greater(Cell(10), ReferenceWidth / 10f);
        }

        [Test]
        public void TheDirectRouteNeverGetsTooLong()
        {
            // El mapa crece, la ruta no: un intento no debe durar minutos.
            foreach (var c in Cases(false))
                Assert.LessOrEqual(Make(c).Solve().Count, 80, c.ToString());
        }

        // ---------------------------------------------------------------- corazón

        [Test]
        public void AHeartIsOnlyAddedWhenAsked()
        {
            foreach (var c in Cases())
                Assert.AreEqual(c.Heart, Make(c).HasHeart, c.ToString());
        }

        [Test]
        public void TheHeartCanBeCollectedOnTheWayToTheExit()
        {
            // No basta con que el corazón sea alcanzable: como el trazo no se puede cruzar,
            // tiene que haber una ruta completa de la entrada a la salida que pase por él.
            foreach (var c in Cases(true))
            {
                var maze = Make(c);
                Assert.IsNotNull(maze.HeartRoute, c.ToString());
                CollectionAssert.Contains(maze.HeartRoute, maze.HeartCell, c.ToString());
                Assert.IsTrue(RouteRunner.CanComplete(maze, maze.HeartRoute, true), c.ToString());
            }
        }

        [Test]
        public void ReachingTheHeartIsHarderThanGoingStraightToTheExit()
        {
            foreach (var c in Cases(true))
            {
                var maze = Make(c);
                var direct = maze.Solve();
                // El corazón no está en el camino corto: hay que desviarse a propósito...
                CollectionAssert.DoesNotContain(direct, maze.HeartCell, c.ToString());
                // ...por una ruta más larga...
                Assert.GreaterOrEqual(maze.HeartRoute.Count, direct.Count + 2, c.ToString());
                // ...y no nada más entrar.
                int distance = 0;
                while (maze.HeartRoute[distance] != maze.HeartCell)
                    distance++;
                Assert.GreaterOrEqual(distance, 4, c.ToString());
            }
        }

        [Test]
        public void TheHeartRouteNeverVisitsACellTwice()
        {
            foreach (var c in Cases(true))
            {
                var maze = Make(c);
                var seen = new HashSet<Vector2Int>();
                foreach (var cell in maze.HeartRoute)
                    Assert.IsTrue(seen.Add(cell), $"{c}: la ruta del corazón repite {cell}");
            }
        }

        [Test]
        public void GeneratingALevelIsQuick()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int count = 0;
            for (int level = 1; level <= LevelsToCheck; level++)
            {
                LevelGenerator.Generate(level, 4242u, true);
                count++;
            }

            watch.Stop();
            // Holgado a propósito: se trata de detectar un nivel que agote los intentos.
            Assert.Less(watch.ElapsedMilliseconds, 100 * count, $"{count} niveles tardaron {watch.ElapsedMilliseconds} ms");
        }
    }
}
