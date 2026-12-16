using Trazo.Core;
using UnityEngine;

namespace Trazo.Game
{
    /// <summary>
    /// Registro local y exploratorio de las pruebas: partidas, finalización por dificultad y
    /// causas de choque. No envía nada fuera del dispositivo; los contadores quedan en
    /// PlayerPrefs y cada evento se escribe en el registro (logcat en Android).
    /// </summary>
    public static class PlayLog
    {
        const string Prefix = "trazo.stats.";

        public static void GameStarted(Difficulty difficulty, MazeData maze)
        {
            Increment($"started.{difficulty}");
            Debug.Log($"[TRAZO] partida iniciada · {difficulty.Label()} · {maze.Name}");
        }

        public static void Crashed(Difficulty difficulty, MazeData maze, TraceStatus cause, float distance, int livesLeft)
        {
            string label = cause == TraceStatus.CrashedSelf ? "trazo" : "pared";
            Increment($"crash.{label}.{difficulty}");
            Debug.Log($"[TRAZO] choque con {label} · {difficulty.Label()} · {maze.Name} · " +
                      $"{distance:0.0} celdas recorridas · vidas restantes: {livesLeft}");
        }

        public static void Won(Difficulty difficulty, MazeData maze, int livesLeft)
        {
            Increment($"won.{difficulty}");
            Debug.Log($"[TRAZO] laberinto completado · {difficulty.Label()} · {maze.Name} · vidas restantes: {livesLeft}");
        }

        public static void GameOver(Difficulty difficulty, MazeData maze)
        {
            Increment($"gameover.{difficulty}");
            Debug.Log($"[TRAZO] fin de partida · {difficulty.Label()} · {maze.Name}");
        }

        public static int Count(string key)
        {
            return PlayerPrefs.GetInt(Prefix + key, 0);
        }

        static void Increment(string key)
        {
            PlayerPrefs.SetInt(Prefix + key, Count(key) + 1);
        }
    }
}
