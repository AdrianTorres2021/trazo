using System;
using System.Collections.Generic;
using NUnit.Framework;
using Trazo.Core;
using Trazo.Game;
using UnityEngine;

namespace Trazo.Tests
{
    public class MazeDataTests
    {
        [Test]
        public void WallsAreMergedIntoLongSegments()
        {
            var maze = MazeData.Parse(
                "+--+  +--+\n" +
                "|        |\n" +
                "+--+  +--+\n", "pasillo");

            Assert.AreEqual(3, maze.Cols);
            Assert.AreEqual(1, maze.Rows);
            Assert.AreEqual(new Vector2Int(1, 0), maze.EntranceCell);
            Assert.AreEqual(new Vector2Int(1, 0), maze.ExitCell);
            Assert.AreEqual(Direction.Up, maze.EntranceSide);
            Assert.AreEqual(Direction.Down, maze.ExitSide);
            // Dos tramos arriba, dos abajo y los dos laterales.
            Assert.AreEqual(6, maze.Walls.Count);
        }

        [Test]
        public void MalformedMazesAreRejected()
        {
            Assert.Throws<FormatException>(() => MazeData.Parse(""));
            Assert.Throws<FormatException>(() => MazeData.Parse("+--+\n|  |\n+--+\n"), "sin entrada ni salida");
            Assert.Throws<FormatException>(() => MazeData.Parse("+  +  +\n|     |\n+  +--+\n"), "dos entradas");
        }

        [Test]
        public void TheIllustrationMazeIsValid()
        {
            Assert.IsNotNull(IllustrationMaze.Get().Solve());
        }

        /// <summary>Sala abierta de 3 × 3 con la entrada a la izquierda (fila 1) y la salida arriba (columna 2).</summary>
        static MazeData SideRoom()
        {
            const int size = 3;
            var wallAbove = new bool[size + 1, size];
            var wallLeft = new bool[size, size + 1];
            for (int i = 0; i < size; i++)
            {
                wallAbove[0, i] = true;
                wallAbove[size, i] = true;
                wallLeft[i, 0] = true;
                wallLeft[i, size] = true;
            }

            return new MazeData("sala lateral", size, size, wallAbove, wallLeft, Direction.Left, 1, Direction.Up, 2);
        }

        [Test]
        public void ASideEntranceStartsOnThatBorderHeadingInwards()
        {
            var maze = SideRoom();
            Assert.AreEqual(new Vector2(0f, 1.5f), maze.StartPosition);
            Assert.AreEqual(Direction.Right, maze.StartHeading);
            Assert.AreEqual(new Vector2(2.5f, 0f), maze.ExitPosition);
            Assert.AreEqual(Direction.Up, maze.ExitHeading);

            var sim = new TraceSimulation(maze);
            Assert.AreEqual(maze.StartPosition, sim.Head);
            Assert.AreEqual(Direction.Right, sim.Heading);
        }

        [Test]
        public void LeavingThroughASideOrTopExitFinishes()
        {
            var sim = new TraceSimulation(SideRoom());
            sim.Advance(2.5f);          // (2.5, 1.5): bajo la salida
            sim.Turn(true);             // yendo a la derecha, la izquierda del puntero es arriba
            Assert.AreEqual(Direction.Up, sim.Heading);
            Assert.AreEqual(TraceStatus.Finished, sim.Advance(3f));
        }

        [Test]
        public void GoingStraightFromASideEntranceHitsTheFarWall()
        {
            var sim = new TraceSimulation(SideRoom());
            Assert.AreEqual(TraceStatus.CrashedWall, sim.Advance(10f));
            Assert.Less(sim.Head.x, 3f);
            Assert.Greater(sim.Head.x, 2.8f);
        }

        [Test]
        public void LeavingBackThroughASideEntranceIsACrash()
        {
            var sim = new TraceSimulation(SideRoom());
            sim.Advance(1f);
            sim.Turn(false);            // hacia abajo
            sim.Advance(0.3f);
            sim.Turn(false);            // de vuelta hacia la entrada, en paralelo al primer tramo
            Assert.AreEqual(TraceStatus.CrashedWall, sim.Advance(3f));
            Assert.Greater(sim.Head.x, -0.1f);
        }
    }

    public class PickupTests
    {
        // Sala abierta de 4 x 4 con la entrada en la columna 1 y la salida en la 2.
        const string OpenRoom =
            "+--+  +--+--+\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+--+--+  +--+\n";

        static TraceSimulation NewSimulation(Vector2 pickup)
        {
            return new TraceSimulation(MazeData.Parse(OpenRoom, "sala")) { Pickup = pickup };
        }

        [Test]
        public void PassingThroughThePickupCollectsIt()
        {
            var sim = NewSimulation(new Vector2(1.5f, 2.5f));
            sim.Advance(1f);
            Assert.IsFalse(sim.PickupCollected, "todavía lejos");
            sim.Advance(1.5f);
            Assert.IsTrue(sim.PickupCollected);
            Assert.AreEqual(TraceStatus.Running, sim.Status);
        }

        [Test]
        public void PassingOneCorridorAwayDoesNotCollectIt()
        {
            var sim = NewSimulation(new Vector2(2.5f, 1.5f));
            sim.Advance(3f);
            Assert.IsFalse(sim.PickupCollected);
        }

        [Test]
        public void ANewAttemptStartsWithoutThePickup()
        {
            var sim = NewSimulation(new Vector2(1.5f, 1.5f));
            sim.Advance(2f);
            Assert.IsTrue(sim.PickupCollected);
            sim.Reset();
            Assert.IsFalse(sim.PickupCollected);
        }
    }

    public class GameSessionTests
    {
        [Test]
        public void EveryGameStartsAtLevelOneWithThreeLives()
        {
            var session = new GameSession();
            session.StartNew(5u);
            session.AdvanceLevel();
            session.LoseLife();

            session.StartNew(6u);
            Assert.AreEqual(1, session.Level);
            Assert.AreEqual(3, session.Lives);
            Assert.AreEqual(6u, session.Seed);
        }

        [Test]
        public void EachCrashCostsExactlyOneLife()
        {
            var session = new GameSession();
            session.StartNew();
            Assert.IsTrue(session.LoseLife());
            Assert.AreEqual(2, session.Lives);
            Assert.IsTrue(session.LoseLife());
            Assert.AreEqual(1, session.Lives);
        }

        [Test]
        public void LivesCarryOverToTheNextLevel()
        {
            var session = new GameSession();
            session.StartNew();
            session.LoseLife();
            session.AdvanceLevel();
            Assert.AreEqual(2, session.Level);
            Assert.AreEqual(2, session.Lives, "un nivel nuevo no repone las vidas");
        }

        [Test]
        public void AHeartRestoresOneLifeButNeverMoreThanThree()
        {
            var session = new GameSession();
            session.StartNew();
            Assert.IsFalse(session.GainLife(), "con tres vidas no se gana otra");
            Assert.AreEqual(3, session.Lives);

            session.LoseLife();
            session.LoseLife();
            Assert.IsTrue(session.GainLife());
            Assert.AreEqual(2, session.Lives);
        }

        [Test]
        public void TheThirdCrashEndsTheGame()
        {
            var session = new GameSession();
            session.StartNew();
            session.LoseLife();
            session.LoseLife();
            Assert.IsFalse(session.LoseLife());
            Assert.IsTrue(session.IsOver);
            Assert.AreEqual(0, session.Lives);

            session.LoseLife();
            Assert.AreEqual(0, session.Lives, "las vidas no bajan de cero");
        }

        [Test]
        public void DifficultyOnlyChangesSpeed()
        {
            var settings = ScriptableObject.CreateInstance<TrazoSettings>();
            Assert.Less(settings.SpeedFor(Difficulty.Easy), settings.SpeedFor(Difficulty.Medium));
            Assert.Less(settings.SpeedFor(Difficulty.Medium), settings.SpeedFor(Difficulty.Hard));
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
