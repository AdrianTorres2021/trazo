using UnityEngine;

namespace Trazo.Game
{
    /// <summary>
    /// Récord de cada dificultad: el nivel más alto al que se ha llegado. Es lo único que se
    /// guarda entre partidas; cada partida vuelve a empezar en el nivel 1.
    /// </summary>
    public static class RunRecords
    {
        const string Prefix = "trazo.record.";

        /// <summary>Nivel más alto alcanzado en esa dificultad, o 0 si aún no se ha jugado.</summary>
        public static int Get(Difficulty difficulty)
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(Prefix + difficulty, 0));
        }

        /// <summary>Anota que se llegó a un nivel. Devuelve true si supera el récord anterior.</summary>
        public static bool Report(Difficulty difficulty, int level)
        {
            if (level <= Get(difficulty))
                return false;
            PlayerPrefs.SetInt(Prefix + difficulty, level);
            PlayerPrefs.Save();
            return true;
        }

        public static void Clear(Difficulty difficulty)
        {
            PlayerPrefs.DeleteKey(Prefix + difficulty);
        }
    }
}
