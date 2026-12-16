using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Trazo.Core;
using Trazo.Game;
using Trazo.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.EditorTools
{
    /// <summary>
    /// Graba clips del juego real para el tráiler: en modo Play, un piloto automático juega
    /// mientras cada fotograma se guarda como PNG a 60 fps exactos. Solo existe en el Editor;
    /// no entra en el APK. Se lanza con TrailerCapture.Run(carpeta) y deja una subcarpeta por
    /// clip con sus fotogramas y un events.json con los momentos de cada sonido.
    /// </summary>
    public static class TrailerCapture
    {
        public const int Fps = 60;

        /// <param name="language">"es" o "en": el idioma en el que se graba la interfaz.</param>
        public static string Run(string outputFolder, string language = "es")
        {
            if (!Application.isPlaying)
                return "Hay que estar en modo Play.";
            var game = UnityEngine.Object.FindFirstObjectByType<TrazoGame>();
            if (game == null)
                return "No hay TrazoGame en la escena.";
            if (_director != null && !_director.Finished)
                return "Ya hay una grabación en marcha.";

            _director = new TrailerDirector();
            _director.Begin(game, outputFolder, language == "en" ? Language.English : Language.Spanish);
            return "Grabación iniciada en " + outputFolder + " (" + language + ")";
        }

        static TrailerDirector _director;

        public static string Status()
        {
            return _director == null ? "sin grabación" : _director.Progress;
        }
    }

    /// <summary>
    /// Guion de la grabación. No es un componente (los del Editor no se pueden añadir en modo
    /// Play): sus corrutinas corren sobre el propio TrazoGame.
    /// </summary>
    public sealed class TrailerDirector
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        TrazoGame _game;
        Language _language;
        string _root;
        string _clipFolder;
        string _clipName;
        int _frame;
        bool _recording;
        readonly List<string> _events = new List<string>();
        readonly List<string> _summary = new List<string>();

        public string Progress { get; private set; } = "preparando";
        public bool Finished { get; private set; }

        public void Begin(TrazoGame game, string outputFolder, Language language)
        {
            _language = language;
            _game = game;
            _root = outputFolder;
            Directory.CreateDirectory(_root);
            _game.StartCoroutine(Script());
            _game.StartCoroutine(CaptureLoop());
        }

        // ---------------------------------------------------------------- guion

        IEnumerator Script()
        {
            Time.captureFramerate = TrailerCapture.Fps;

            // La interfaz se graba en el idioma pedido y al terminar vuelve al que había.
            var previous = Loc.Current;
            _game.GoHome();
            _game.ChangeLanguage(_language);
            yield return Frames(10);
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
                RunRecords.Clear(d);
            RunRecords.Report(Difficulty.Easy, 46);
            RunRecords.Report(Difficulty.Medium, 27);
            RunRecords.Report(Difficulty.Hard, 14);
            yield return Frames(20);

            // 1. Inicio.
            _game.GoHome();
            yield return Frames(30);
            BeginClip("inicio");
            yield return Frames(90);
            EndClip();

            // 2. Dificultad: la selección recorre las tres tarjetas.
            _game.OpenDifficulty();
            var difficulty = Root.Q<DifficultyScreen>();
            difficulty.Selected = Difficulty.Easy;
            yield return Frames(30);
            BeginClip("dificultad");
            yield return Frames(40);
            Mark("click");
            difficulty.Selected = Difficulty.Medium;
            yield return Frames(45);
            Mark("click");
            difficulty.Selected = Difficulty.Hard;
            yield return Frames(70);
            EndClip();

            // 3. Una partida completa de un nivel sencillo, desde el final de la cuenta atrás.
            yield return PlayLevel("juego", Difficulty.Medium, 2026u, 7, 3, false, 50, 110);

            // 4. Montaje de laberintos cada vez más grandes, a velocidad alta.
            yield return PlayLevel("nivel20", Difficulty.Hard, 11u, 20, 3, false, 0, 0, 210);
            yield return PlayLevel("nivel45", Difficulty.Hard, 12u, 45, 3, false, 0, 0, 210);
            yield return PlayLevel("nivel75", Difficulty.Hard, 4u, 75, 3, false, 0, 0, 210);
            yield return PlayLevel("nivel101", Difficulty.Hard, 4u, 101, 3, false, 0, 0, 210);

            // 5. Corazón: con una vida menos, el desvío para recuperarla.
            yield return PlayLevel("corazon", Difficulty.Medium, 77u, 9, 2, true, 0, 40);

            // 6. Choque: seguir recto hasta la pared.
            yield return Crash("choque", Difficulty.Medium, 31u, 6);

            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
                RunRecords.Clear(d);
            PlayerPrefs.Save();
            _game.GoHome();
            _game.ChangeLanguage(previous);
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(_root, "clips.json"), "[\n" + string.Join(",\n", _summary) + "\n]\n");
            Progress = "terminado";
            Finished = true;
        }

        VisualElement Root => _game.GetComponent<UIDocument>().rootVisualElement;

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        void JumpTo(Difficulty difficulty, uint seed, int level, int lives)
        {
            _game.GoHome();
            _game.StartGame(difficulty, seed);
            typeof(GameSession).GetProperty("Level").SetValue(_game.Session, level);
            for (int i = GameSession.MaxLives; i > lives; i--)
                _game.Session.LoseLife();
            typeof(TrazoGame).GetMethod("StartLevel", Private).Invoke(_game, null);
        }

        /// <summary>
        /// Juega un nivel con el piloto automático. Graba desde <paramref name="leadIn"/>
        /// fotogramas antes de que el lápiz arranque y, si <paramref name="maxFrames"/> es 0,
        /// hasta <paramref name="tail"/> fotogramas después del aviso de victoria.
        /// </summary>
        IEnumerator PlayLevel(string clip, Difficulty difficulty, uint seed, int level, int lives, bool viaHeart,
            int leadIn, int tail, int maxFrames = 0)
        {
            JumpTo(difficulty, seed, level, lives);
            var maze = _game.Simulation.Maze;
            IReadOnlyList<Vector2Int> route = viaHeart && maze.HasHeart ? maze.HeartRoute : maze.Solve();

            // La cuenta atrás dura 3 x 0,8 s = 144 fotogramas.
            int skip = Mathf.Max(0, 144 - leadIn);
            yield return Frames(skip);
            BeginClip(clip);
            while (_game.State == GameState.Preparing)
                yield return null;
            Mark("go");
            Mark("pencil_on");

            int index = 0;
            int livesBefore = _game.Session.Lives;
            int played = 0;
            while (_game.State == GameState.Playing)
            {
                var sim = _game.Simulation;
                while (index < route.Count)
                {
                    var center = new Vector2(route[index].x + 0.5f, route[index].y + 0.5f);
                    if (Vector2.Dot(center - sim.Head, sim.Heading.ToVector()) > 0f)
                        break;
                    var want = index + 1 < route.Count ? route[index + 1] - route[index] : maze.ExitHeading.ToCellOffset();
                    if (sim.Heading.ToCellOffset() != want)
                    {
                        bool left = sim.Heading.TurnLeft().ToCellOffset() == want;
                        _game.Turn(left);
                        Mark("turn");
                        _game.StartCoroutine(PressButton(left));
                    }

                    index++;
                }

                if (_game.Session.Lives > livesBefore)
                {
                    livesBefore = _game.Session.Lives;
                    Mark("heart");
                }

                played++;
                if (maxFrames > 0 && played >= maxFrames)
                    break;
                yield return null;
            }

            Mark("pencil_off");
            if (maxFrames == 0)
            {
                if (_game.State == GameState.Winning)
                    Mark("win");
                while (_game.State == GameState.Winning)
                    yield return null;
                yield return Frames(tail);
            }

            EndClip();
        }

        IEnumerator Crash(string clip, Difficulty difficulty, uint seed, int level)
        {
            JumpTo(difficulty, seed, level, 3);
            yield return Frames(144 - 20);
            BeginClip(clip);
            while (_game.State == GameState.Preparing)
                yield return null;
            Mark("go");
            Mark("pencil_on");
            while (_game.State == GameState.Playing)
                yield return null;
            Mark("pencil_off");
            Mark("crash");
            yield return Frames(120);
            EndClip();
        }

        /// <summary>El piloto no toca la pantalla: se ilumina la flecha para que se vea el giro.</summary>
        IEnumerator PressButton(bool left)
        {
            var buttons = Root.Q<PlayScreen>().Query<TurnButton>().ToList();
            if (buttons.Count < 2)
                yield break;
            var button = buttons[left ? 0 : 1];
            button.AddToClassList("turn-button--pressed");
            yield return Frames(9);
            button.RemoveFromClassList("turn-button--pressed");
        }

        // ---------------------------------------------------------------- grabación

        void BeginClip(string name)
        {
            _clipName = name;
            _clipFolder = Path.Combine(_root, name);
            if (Directory.Exists(_clipFolder))
                Directory.Delete(_clipFolder, true);
            Directory.CreateDirectory(_clipFolder);
            _frame = 0;
            _events.Clear();
            _recording = true;
            Progress = "grabando " + name;
        }

        void EndClip()
        {
            _recording = false;
            _summary.Add("  {\"clip\": \"" + _clipName + "\", \"frames\": " + _frame + ", \"events\": [" +
                         string.Join(", ", _events) + "]}");
        }

        void Mark(string what)
        {
            if (_recording)
                _events.Add("{\"frame\": " + _frame + ", \"type\": \"" + what + "\"}");
        }

        IEnumerator CaptureLoop()
        {
            var wait = new WaitForEndOfFrame();
            while (!Finished)
            {
                yield return wait;
                if (!_recording)
                    continue;

                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_clipFolder, "f_" + _frame.ToString("00000") + ".png"), texture.EncodeToPNG());
                if (_frame == 0)
                    Progress = "grabando " + _clipName + " a " + texture.width + "x" + texture.height;
                UnityEngine.Object.Destroy(texture);
                _frame++;
            }
        }
    }
}
