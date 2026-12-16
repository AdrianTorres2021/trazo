using NUnit.Framework;
using Trazo.Core;
using UnityEngine;

namespace Trazo.Tests
{
    public class TraceSimulationTests
    {
        // Sala abierta de 4 × 4 con la entrada en la columna 1 y la salida en la 2.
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

        static TraceSimulation NewSimulation()
        {
            return new TraceSimulation(MazeData.Parse(OpenRoom, "sala"));
        }

        [Test]
        public void StartsAtEntranceHeadingDown()
        {
            var sim = NewSimulation();
            Assert.AreEqual(new Vector2(1.5f, 0f), sim.Head);
            Assert.AreEqual(Direction.Down, sim.Heading);
            Assert.AreEqual(TraceStatus.Running, sim.Status);
        }

        [Test]
        public void TurnsAreRelativeToHeading()
        {
            // Bajando por la pantalla, la izquierda del puntero es la derecha de la pantalla.
            Assert.AreEqual(Direction.Right, Direction.Down.TurnLeft());
            Assert.AreEqual(Direction.Left, Direction.Down.TurnRight());
            Assert.AreEqual(Direction.Left, Direction.Up.TurnLeft());
            Assert.AreEqual(Direction.Right, Direction.Up.TurnRight());
        }

        [Test]
        public void GoingStraightHitsTheBottomWall()
        {
            var sim = NewSimulation();
            Assert.AreEqual(TraceStatus.CrashedWall, sim.Advance(10f));
            // Se detiene al tocar la pared, no la atraviesa.
            Assert.Less(sim.Head.y, 4f);
            Assert.Greater(sim.Head.y, 3.8f);
        }

        [Test]
        public void MovementStopsAfterACrash()
        {
            var sim = NewSimulation();
            sim.Advance(10f);
            Vector2 where = sim.Head;
            sim.Advance(5f);
            Assert.AreEqual(where, sim.Head);
            Assert.IsFalse(sim.Turn(true));
        }

        [Test]
        public void TurningDoesNotCollideWithTheSegmentJustDrawn()
        {
            var sim = NewSimulation();
            sim.Advance(1.5f);
            sim.Turn(true);
            Assert.AreEqual(TraceStatus.Running, sim.Advance(0.04f));
            Assert.AreEqual(TraceStatus.Running, sim.Advance(1f));
            Assert.AreEqual(2, sim.Corners.Count);
        }

        [Test]
        public void CrossingAnEarlierSegmentIsACrash()
        {
            var sim = NewSimulation();
            sim.Advance(2.5f);          // baja hasta (1.5, 2.5)
            sim.Turn(true);             // hacia la derecha de la pantalla
            sim.Advance(1f);            // (2.5, 2.5)
            sim.Turn(true);             // hacia arriba
            sim.Advance(1f);            // (2.5, 1.5)
            sim.Turn(true);             // hacia la izquierda: cruza el primer tramo en x = 1.5
            Assert.AreEqual(TraceStatus.CrashedSelf, sim.Advance(2f));
            Assert.Greater(sim.Head.x, 1.5f);
        }

        [Test]
        public void ReversingOntoTheTraceIsACrash()
        {
            var sim = NewSimulation();
            sim.Advance(2f);
            sim.Turn(true);
            sim.Turn(true);             // media vuelta inmediata: vuelve sobre su propio trazo
            Assert.AreEqual(TraceStatus.CrashedSelf, sim.Advance(0.5f));
        }

        [Test]
        public void ATightUTurnIsACrash()
        {
            var sim = NewSimulation();
            sim.Advance(2f);
            sim.Turn(true);
            sim.Advance(0.05f);         // tramo demasiado corto para separar las dos pasadas
            sim.Turn(true);
            Assert.AreEqual(TraceStatus.CrashedSelf, sim.Advance(0.5f));
        }

        [Test]
        public void AWideUTurnIsAllowed()
        {
            var sim = NewSimulation();
            sim.Advance(2f);
            sim.Turn(true);
            sim.Advance(0.5f);
            sim.Turn(true);
            Assert.AreEqual(TraceStatus.Running, sim.Advance(1f));
        }

        [Test]
        public void OppositeTurnsInTheSameInstantCancelOut()
        {
            var sim = NewSimulation();
            sim.Advance(1f);
            sim.Turn(true);
            sim.Turn(false);
            Assert.AreEqual(Direction.Down, sim.Heading);
            Assert.AreEqual(TraceStatus.Running, sim.Advance(1f));
        }

        [Test]
        public void LeavingThroughTheEntranceIsACrash()
        {
            var sim = NewSimulation();
            sim.Advance(1f);
            sim.Turn(true);
            sim.Advance(0.3f);
            sim.Turn(true);             // sube en paralelo al primer tramo, aún dentro del hueco
            Assert.AreEqual(TraceStatus.CrashedWall, sim.Advance(3f));
            Assert.Greater(sim.Head.y, -0.1f);
        }

        [Test]
        public void ReachingTheExitFinishesWithoutCrashing()
        {
            var sim = NewSimulation();
            sim.Advance(2.5f);          // (1.5, 2.5)
            sim.Turn(true);             // derecha de la pantalla
            sim.Advance(1f);            // (2.5, 2.5): columna de la salida
            sim.Turn(false);            // otra vez hacia abajo
            Assert.AreEqual(TraceStatus.Finished, sim.Advance(5f));
            Assert.IsFalse(sim.IsCrashed);
        }

        [Test]
        public void ResetClearsTheTraceAndReturnsToTheEntrance()
        {
            var sim = NewSimulation();
            sim.Advance(1f);
            sim.Turn(false);
            sim.Advance(10f);
            Assert.IsTrue(sim.IsCrashed);

            sim.Reset();
            Assert.AreEqual(TraceStatus.Running, sim.Status);
            Assert.AreEqual(sim.Maze.StartPosition, sim.Head);
            Assert.AreEqual(Direction.Down, sim.Heading);
            Assert.AreEqual(1, sim.Corners.Count);
            Assert.AreEqual(0f, sim.DistanceTravelled);
        }
    }
}
