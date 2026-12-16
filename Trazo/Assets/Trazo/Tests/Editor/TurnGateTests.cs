using NUnit.Framework;
using Trazo.Core;

namespace Trazo.Tests
{
    public class TurnGateTests
    {
        // Sala abierta de 4 × 4 con la entrada arriba: sitio de sobra para dar media vuelta.
        const string Room =
            "+--+  +--+--+\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+  +  +  +  +\n" +
            "|           |\n" +
            "+--+--+  +--+\n";

        [Test]
        public void DeliberateDoubleTapMakesAUTurn()
        {
            // El toque doble más rápido que hace un dedo ronda los 80 ms: tiene que contar.
            var gate = new TurnGate();
            Assert.IsTrue(gate.TryAccept(false, 4.00));
            Assert.IsFalse(gate.TryAccept(false, 4.03), "toque fantasma");
            Assert.IsTrue(gate.TryAccept(false, 4.08), "toque doble rápido");
            Assert.IsTrue(gate.TryAccept(false, 4.16), "y un tercero");
        }

        [Test]
        public void TheTightestUTurnTheGateAllowsDoesNotCrash()
        {
            // Si la espera fuera más corta que lo que tarda el lápiz en separarse de su trazo,
            // el segundo giro aceptado chocaría siempre. Se comprueba con la velocidad más baja.
            var settings = UnityEngine.ScriptableObject.CreateInstance<Trazo.Game.TrazoSettings>();
            float gap = settings.easySpeed * settings.turnDebounce;
            Assert.Greater(gap, settings.pointerRadius + settings.traceHalfWidth);

            var simulation = new TraceSimulation(MazeData.Parse(Room, "sala"))
            {
                PointerRadius = settings.pointerRadius,
                WallHalfWidth = settings.wallHalfWidth,
                TraceHalfWidth = settings.traceHalfWidth,
            };
            simulation.Advance(1.5f);
            simulation.Turn(false);
            simulation.Advance(gap);
            simulation.Turn(false);
            simulation.Advance(1f);
            Assert.AreEqual(TraceStatus.Running, simulation.Status);
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void RepeatedTurnToTheSameSideInsideTheWindowIsIgnored()
        {
            var gate = new TurnGate { MinInterval = 0.12f };
            Assert.IsTrue(gate.TryAccept(false, 10.00));
            Assert.IsFalse(gate.TryAccept(false, 10.00), "mismo instante");
            Assert.IsFalse(gate.TryAccept(false, 10.05), "50 ms después");
            Assert.IsTrue(gate.TryAccept(false, 10.13), "pasada la espera");
        }

        [Test]
        public void OppositeTurnIsNeverDelayed()
        {
            var gate = new TurnGate { MinInterval = 0.12f };
            Assert.IsTrue(gate.TryAccept(true, 5.00));
            Assert.IsTrue(gate.TryAccept(false, 5.00));
            Assert.IsTrue(gate.TryAccept(true, 5.13));
        }

        [Test]
        public void IgnoredTurnsDoNotExtendTheWait()
        {
            var gate = new TurnGate { MinInterval = 0.12f };
            Assert.IsTrue(gate.TryAccept(true, 1.00));
            Assert.IsFalse(gate.TryAccept(true, 1.10));
            Assert.IsTrue(gate.TryAccept(true, 1.13), "la espera cuenta desde el giro aceptado");
        }

        [Test]
        public void ResetAndZeroIntervalAcceptEverything()
        {
            var gate = new TurnGate { MinInterval = 0.12f };
            Assert.IsTrue(gate.TryAccept(true, 2.00));
            gate.Reset();
            Assert.IsTrue(gate.TryAccept(true, 2.01));

            var open = new TurnGate { MinInterval = 0f };
            Assert.IsTrue(open.TryAccept(false, 3.00));
            Assert.IsTrue(open.TryAccept(false, 3.00));
        }

        [Test]
        public void DoubleTapWithoutTheGateWouldReverseOntoTheTrace()
        {
            // Documenta el fallo original: dos giros iguales seguidos hacen una U y chocan
            // contra el propio trazo. Con el filtro, el segundo no llega a la simulación.
            var unguarded = new TraceSimulation(MazeData.Parse(Room, "sala"));
            unguarded.Advance(1.5f);
            unguarded.Turn(false);
            unguarded.Turn(false);
            unguarded.Advance(0.5f);
            Assert.AreEqual(TraceStatus.CrashedSelf, unguarded.Status);

            var guarded = new TraceSimulation(MazeData.Parse(Room, "sala"));
            var gate = new TurnGate { MinInterval = 0.12f };
            guarded.Advance(1.5f);
            if (gate.TryAccept(false, 0.0))
                guarded.Turn(false);
            if (gate.TryAccept(false, 0.03))
                guarded.Turn(false);
            guarded.Advance(0.5f);
            Assert.AreEqual(TraceStatus.Running, guarded.Status);
            Assert.AreEqual(1, guarded.TurnCount);
        }
    }
}
