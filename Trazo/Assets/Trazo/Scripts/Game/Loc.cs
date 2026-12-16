using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trazo.Game
{
    /// <summary>Idiomas del juego. El orden es el de las columnas de la tabla de <see cref="Loc"/>.</summary>
    public enum Language
    {
        Spanish = 0,
        English = 1,
    }

    /// <summary>
    /// Todos los textos del juego, en todos los idiomas, y el idioma elegido. Es la única
    /// fuente: las pantallas piden cada texto con <see cref="T(string)"/> y nunca escriben uno
    /// a mano. El nombre TRAZO y las dificultades EASY, MEDIUM y HARD no pasan por aquí porque
    /// son iguales en todos los idiomas.
    ///
    /// Para añadir un idioma: un valor más en <see cref="Language"/>, su nombre en
    /// <see cref="NativeNames"/> y una columna más en cada fila de la tabla. Las pruebas
    /// fallan si a alguna fila le falta.
    /// </summary>
    public static class Loc
    {
        const string PrefKey = "trazo.lang";

        /// <summary>Cada idioma, escrito en ese mismo idioma, para el selector.</summary>
        public static readonly string[] NativeNames = { "Español", "English" };

        static bool _loaded;
        static Language _current = Language.Spanish;

        /// <summary>Se lanza después de cambiar de idioma.</summary>
        public static event Action Changed;

        public static Language Current
        {
            get
            {
                EnsureLoaded();
                return _current;
            }
        }

        /// <summary>
        /// La primera vez se toma el idioma del teléfono; después, el que el jugador haya elegido.
        /// </summary>
        static void EnsureLoaded()
        {
            if (_loaded)
                return;
            _loaded = true;

            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            _current = Enum.IsDefined(typeof(Language), saved)
                ? (Language)saved
                : FromSystem(Application.systemLanguage);
        }

        /// <summary>Idioma del juego que corresponde al del sistema: español, o inglés para el resto.</summary>
        public static Language FromSystem(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.Spanish:
                case SystemLanguage.Catalan:
                case SystemLanguage.Basque:
                    return Language.Spanish;
                default:
                    return Language.English;
            }
        }

        /// <summary>Cambia el idioma y lo recuerda para la próxima vez.</summary>
        public static void Set(Language language)
        {
            EnsureLoaded();
            if (_current == language)
                return;

            _current = language;
            PlayerPrefs.SetInt(PrefKey, (int)language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Texto en el idioma actual.</summary>
        public static string T(string key)
        {
            return In(Current, key);
        }

        /// <summary>Texto con huecos {0}, {1}… rellenos.</summary>
        public static string T(string key, params object[] args)
        {
            return string.Format(In(Current, key), args);
        }

        /// <summary>Texto en un idioma concreto, sea cual sea el elegido.</summary>
        public static string In(Language language, string key)
        {
            if (Table.TryGetValue(key, out string[] texts) && (int)language < texts.Length)
                return texts[(int)language];

            // Un texto que falta se ve en pantalla tal cual, para que no pase inadvertido.
            Debug.LogWarning($"TRAZO: falta el texto «{key}» en {language}.");
            return key;
        }

        public static IEnumerable<string> Keys => Table.Keys;

        /// <summary>Cuántas columnas tiene una fila; las pruebas comprueban que son todas.</summary>
        public static int ColumnsOf(string key) => Table[key].Length;

        // Clave → { español, inglés }.
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // Inicio
            { "home.tagline", new[] { "Encuentra la salida\nsin cruzar tu trazo.", "Find the exit\nwithout crossing your line." } },
            { "home.play", new[] { "Jugar", "Play" } },
            { "home.howto", new[] { "Cómo jugar", "How to play" } },
            { "home.note", new[] { "Laberintos a lápiz", "Pencil mazes" } },

            // Dificultad
            { "difficulty.title", new[] { "Elige la dificultad", "Pick a difficulty" } },
            { "difficulty.speed.easy", new[] { "Velocidad baja", "Low speed" } },
            { "difficulty.speed.medium", new[] { "Velocidad media", "Medium speed" } },
            { "difficulty.speed.hard", new[] { "Velocidad alta", "High speed" } },
            { "difficulty.record", new[] { "RÉCORD", "BEST" } },
            { "difficulty.note", new[] { "Empiezas en el nivel 1.\n¡Supera tu récord!", "You start at level 1.\nBeat your best!" } },
            { "difficulty.start", new[] { "Empezar", "Start" } },

            // Cómo jugar
            { "howto.title", new[] { "Cómo jugar", "How to play" } },
            {
                "howto.text", new[]
                {
                    "Avanzas automáticamente.\nToca una flecha para girar 90°.\nEvita las paredes y tu propio trazo.",
                    "You move on your own.\nTap an arrow to turn 90°.\nAvoid the walls and your own line.",
                }
            },
            {
                // Versión web en un ordenador: se gira con el teclado.
                "howto.text.keys", new[]
                {
                    "Avanzas automáticamente.\nGira 90° con las flechas o con A y D.\nEvita las paredes y tu propio trazo.",
                    "You move on your own.\nTurn 90° with the arrow keys or A and D.\nAvoid the walls and your own line.",
                }
            },
            { "howto.note", new[] { "Cada choque cuesta un corazón.", "Every crash costs a heart." } },
            { "howto.ok", new[] { "Entendido", "Got it" } },

            // Partida
            { "play.left", new[] { "Izquierda", "Left" } },
            { "play.right", new[] { "Derecha", "Right" } },
            { "play.level", new[] { "NIVEL {0}", "LEVEL {0}" } },
            { "play.exit", new[] { "SALIDA", "EXIT" } },
            { "play.ready", new[] { "Prepárate", "Get ready" } },
            { "play.footer", new[] { "Gira a tiempo. Encuentra la salida.", "Turn in time. Find the exit." } },

            // Pausa
            { "pause.title", new[] { "Pausa", "Paused" } },
            { "pause.resume", new[] { "Continuar", "Resume" } },
            { "pause.home", new[] { "Volver al inicio", "Back to menu" } },
            { "pause.music", new[] { "Música", "Music" } },
            { "pause.sfx", new[] { "Efectos", "Sounds" } },
            { "pause.pencil", new[] { "Lápiz en el mapa", "Pencil on the map" } },

            // Vida perdida
            { "crash.title", new[] { "¡Choque!", "Crash!" } },
            { "crash.lives.one", new[] { "Te queda 1 vida.", "1 life left." } },
            { "crash.lives.many", new[] { "Te quedan {0} vidas.", "{0} lives left." } },
            { "crash.note", new[] { "Volverás a la entrada sin trazo.", "Back to the entrance, line erased." } },
            { "crash.retry", new[] { "Reintentar", "Try again" } },

            // Fin de partida
            { "over.title", new[] { "Sin vidas", "Out of lives" } },
            { "over.reached", new[] { "Llegaste al nivel {0}.", "You reached level {0}." } },
            { "over.newrecord", new[] { "¡Nuevo récord!", "New best!" } },
            { "over.record", new[] { "Tu récord: nivel {0}", "Your best: level {0}" } },
            { "over.again", new[] { "Jugar de nuevo", "Play again" } },
            { "over.difficulty", new[] { "Cambiar dificultad", "Change difficulty" } },
            { "over.home", new[] { "Inicio", "Home" } },

            // Nivel superado
            { "win.title", new[] { "¡Lo lograste!", "You made it!" } },
            { "win.body", new[] { "Nivel {0} superado.", "Level {0} complete." } },
            { "win.next", new[] { "Siguiente nivel", "Next level" } },

            // Confirmación antes de volver al inicio
            { "confirm.title", new[] { "¿Volver al inicio?", "Back to menu?" } },
            { "confirm.body", new[] { "Perderás esta partida:\nvas por el nivel {0}.", "You'll lose this run:\nyou're on level {0}." } },
            { "confirm.yes", new[] { "Sí", "Yes" } },
            { "confirm.no", new[] { "No", "No" } },
        };
    }
}
