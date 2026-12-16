namespace Trazo.Game
{
    /// <summary>
    /// Estado de una partida. Una partida empieza en el nivel 1 con tres vidas y sigue nivel
    /// tras nivel hasta quedarse sin ninguna: las vidas no se reponen al cambiar de nivel, solo
    /// recogiendo el corazón que aparece en el laberinto cuando falta alguna.
    /// </summary>
    public sealed class GameSession
    {
        public const int MaxLives = 3;

        public int Lives { get; private set; } = MaxLives;
        public Difficulty Difficulty { get; set; } = Difficulty.Medium;

        /// <summary>Nivel en juego, de 1 en adelante.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Semilla de la partida: decide qué laberintos salen en ella.</summary>
        public uint Seed { get; private set; }

        public bool IsOver => Lives <= 0;

        /// <summary>Comienza una partida nueva: nivel 1, todas las vidas y laberintos nuevos.</summary>
        public void StartNew(uint seed = 0u)
        {
            Lives = MaxLives;
            Level = 1;
            Seed = seed;
        }

        /// <summary>Pasa al nivel siguiente conservando las vidas que queden.</summary>
        public void AdvanceLevel()
        {
            Level++;
        }

        /// <summary>Descuenta exactamente una vida. Devuelve true si aún se puede reintentar.</summary>
        public bool LoseLife()
        {
            if (Lives > 0)
                Lives--;
            return Lives > 0;
        }

        /// <summary>Suma una vida sin pasar del máximo. Devuelve true si se ganó.</summary>
        public bool GainLife()
        {
            if (Lives >= MaxLives)
                return false;
            Lives++;
            return true;
        }
    }
}
