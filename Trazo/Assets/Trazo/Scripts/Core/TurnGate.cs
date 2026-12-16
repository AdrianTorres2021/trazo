namespace Trazo.Core
{
    /// <summary>
    /// Filtra el toque fantasma: en una pantalla táctil, apoyar la punta del dedo y después
    /// la yema puede contar como dos toques casi simultáneos, y el segundo giro haría una U
    /// sobre el propio trazo.
    ///
    /// La espera tiene que quedar por debajo de lo que tarda un toque doble hecho a propósito
    /// (unos 80 ms el más rápido), porque dos giros iguales seguidos son la media vuelta
    /// cerrada, una jugada normal. Con 120 ms el juego se comía esos toques dobles.
    /// </summary>
    public sealed class TurnGate
    {
        double _lastLeft = double.NegativeInfinity;
        double _lastRight = double.NegativeInfinity;

        /// <summary>Segundos mínimos entre dos giros aceptados hacia el mismo lado. 0 lo desactiva.</summary>
        public float MinInterval = 0.06f;

        /// <summary>Devuelve true si el giro cuenta. Solo los giros aceptados reinician la espera.</summary>
        public bool TryAccept(bool left, double now)
        {
            double last = left ? _lastLeft : _lastRight;
            if (now - last < MinInterval)
                return false;

            if (left)
                _lastLeft = now;
            else
                _lastRight = now;
            return true;
        }

        public void Reset()
        {
            _lastLeft = double.NegativeInfinity;
            _lastRight = double.NegativeInfinity;
        }
    }
}
