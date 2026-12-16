using Trazo.Audio;
using Trazo.Core;
using Trazo.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Trazo.Game
{
    public enum GameState
    {
        Home,
        Difficulty,
        HowTo,
        Preparing,
        Playing,
        Paused,
        Crashing,
        LifeLost,
        GameOver,
        Winning,
        Won,
    }

    /// <summary>
    /// Controlador principal. Recorre el flujo
    /// Inicio → Dificultad → Preparación → Partida → Victoria o vida perdida → Reintento o fin,
    /// mueve la simulación y mantiene la interfaz y el audio al día.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TrazoGame : MonoBehaviour
    {
        const string PencilKey = "trazo.pencil";
        const float MaxFrameTime = 0.05f;
        const float ExitGlide = 0.45f;

        TrazoSettings _settings;
        AudioManager _audio;
        TrazoUI _ui;
        TraceSimulation _simulation;
        MazeData _maze;

        // Lo que se dibuja: igual a la simulación salvo el deslizamiento final tras la salida.
        Vector2 _visualHead;

        int _countdownNumber;
        float _countdownTimer;
        float _stateTimer;
        float _exitGlide;
        bool _heartTaken;
        float _countdownStep;
        int _recordAtStart;

        readonly TurnGate _turnGate = new TurnGate();
        bool _pencilShown = true;
        bool _confirmingHome;
        bool _trailerOpen;

        public GameState State { get; private set; } = GameState.Home;
        public GameSession Session { get; } = new GameSession();
        public TraceSimulation Simulation => _simulation;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
#if UNITY_WEBGL && !UNITY_EDITOR
            // En el navegador el ritmo lo marca la propia página; fijar aquí los fps lo haría
            // ir a tirones.
            Application.targetFrameRate = -1;
#else
            // En móvil Unity limita a 30 fps por defecto; el trazo necesita fluidez.
            Application.targetFrameRate = 60;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            Initialize();
        }

        /// <summary>
        /// Construye la interfaz y enlaza sus eventos. También se llama desde Update si el
        /// Editor recompila scripts en pleno modo Play: esa recarga borra todo el estado no
        /// serializado sin volver a ejecutar Awake ni Start, y así el juego regresa al inicio
        /// en lugar de quedarse en blanco.
        /// </summary>
        void Initialize()
        {
            _settings = TrazoSettings.Instance;
            _audio = GetComponent<AudioManager>();
            if (_audio == null)
                _audio = gameObject.AddComponent<AudioManager>();

            _pencilShown = PlayerPrefs.GetInt(PencilKey, 1) == 1;
            _turnGate.MinInterval = _settings.turnDebounce;

            // La interfaz se construye entera con los textos del idioma actual. Vaciar antes la
            // raíz permite reconstruirla al cambiar de idioma sin dejar la anterior debajo.
            var document = GetComponent<UIDocument>();
            document.rootVisualElement.Clear();
            _ui = new TrazoUI(document.rootVisualElement, IllustrationMaze.Get());
            Ui.ClickFeedback = () => _audio.Play(Sfx.Click);

            _ui.Home.PlayClicked += OpenDifficulty;
            _ui.Home.HowToClicked += OpenHowTo;
            _ui.Home.LanguageChosen += ChangeLanguage;
            _ui.Home.TrailerClicked += OpenTrailer;
            _ui.Difficulty.BackClicked += GoHome;
            _ui.Difficulty.StartClicked += StartGame;
            _ui.HowTo.BackClicked += GoHome;

            var play = _ui.Play;
            play.TurnLeftPressed += () => Turn(true);
            play.TurnRightPressed += () => Turn(false);
            play.PauseClicked += Pause;
            play.ResumeClicked += Resume;
            play.HomeClicked += AskHome;
            play.HomeConfirmed += ConfirmHome;
            play.HomeCancelled += CancelHome;
            play.RetryClicked += Retry;
            play.PlayAgainClicked += PlayAgain;
            play.ChangeDifficultyClicked += OpenDifficulty;
            play.NextLevelClicked += NextLevel;
            play.MusicToggled += () =>
            {
                _audio.SetMusicOn(!_audio.MusicOn);
                play.SetAudioToggles(_audio.MusicOn, _audio.SfxOn);
            };
            play.SfxToggled += () =>
            {
                _audio.SetSfxOn(!_audio.SfxOn);
                _audio.Play(Sfx.Click);
                play.SetAudioToggles(_audio.MusicOn, _audio.SfxOn);
            };
            play.SetAudioToggles(_audio.MusicOn, _audio.SfxOn);
            play.PencilToggled += () =>
            {
                _pencilShown = !_pencilShown;
                PlayerPrefs.SetInt(PencilKey, _pencilShown ? 1 : 0);
                PlayerPrefs.Save();
                _audio.Play(Sfx.Click);
                ApplyPencilPreference();
            };
            ApplyPencilPreference();

            GoHome();
        }

        /// <summary>El lápiz es opcional: hay quien prefiere ver solo el trazo.</summary>
        void ApplyPencilPreference()
        {
            _ui.Play.Maze.PencilBodyVisible = _pencilShown;
            _ui.Play.SetPencilToggle(_pencilShown);
        }

        // ---------------------------------------------------------------- navegación

        public void GoHome()
        {
            State = GameState.Home;
            _confirmingHome = false;
            _audio.SetPencil(false);
            _ui.Play.ShowModal(PlayModal.None);
            _ui.Show(_ui.Home);
        }

        /// <summary>
        /// Volver al inicio abandona la partida, así que nunca ocurre con un solo toque:
        /// primero se pregunta. Solo se ofrece en la pausa y al quedarse sin vidas.
        /// </summary>
        public void AskHome()
        {
            if (_confirmingHome || (State != GameState.Paused && State != GameState.GameOver))
                return;

            _confirmingHome = true;
            // Al quedarse sin vidas la partida ya terminó: no hay nada que advertir.
            _ui.Play.ShowHomeConfirm(State == GameState.Paused ? Session.Level : 0);
        }

        public void ConfirmHome()
        {
            if (_confirmingHome)
                GoHome();
        }

        public void CancelHome()
        {
            if (!_confirmingHome)
                return;

            _confirmingHome = false;
            _ui.Play.HideHomeConfirm();
        }

        /// <summary>
        /// Enseña el tráiler desde la portada. La música del juego se detiene mientras suena
        /// el vídeo y sigue por donde iba cuando la página avisa de que se cerró.
        /// </summary>
        public void OpenTrailer()
        {
            if (State != GameState.Home || _trailerOpen)
                return;

            string language = Loc.Current == Language.Spanish ? "es" : "en";
            if (!TrailerPlayer.Open(language, gameObject.name, nameof(OnTrailerClosed)))
                return;

            _trailerOpen = true;
            AudioListener.pause = true;
        }

        /// <summary>Lo llama la página web (SendMessage) al cerrarse el vídeo.</summary>
        [Preserve]
        public void OnTrailerClosed()
        {
            _trailerOpen = false;
            AudioListener.pause = false;
        }

        public void OpenHowTo()
        {
            State = GameState.HowTo;
            _ui.Show(_ui.HowTo);
        }

        public void OpenDifficulty()
        {
            State = GameState.Difficulty;
            _ui.Play.ShowModal(PlayModal.None);
            _ui.Difficulty.Selected = Session.Difficulty;
            _ui.Difficulty.SetRecords(
                RunRecords.Get(Difficulty.Easy),
                RunRecords.Get(Difficulty.Medium),
                RunRecords.Get(Difficulty.Hard));
            _ui.Show(_ui.Difficulty);
        }

        // ---------------------------------------------------------------- partida

        /// <summary>
        /// Comienza una partida nueva: nivel 1, tres vidas y una semilla nueva, de modo que los
        /// laberintos no se repiten de una partida a otra. La dificultad solo fija la velocidad;
        /// el objetivo es llegar más lejos que el récord de esa dificultad.
        /// </summary>
        public void StartGame(Difficulty difficulty)
        {
            StartGame(difficulty, NewSeed());
        }

        /// <summary>Partida con una semilla concreta, para poder repetirla al depurar.</summary>
        public void StartGame(Difficulty difficulty, uint seed)
        {
            Session.Difficulty = difficulty;
            Session.StartNew(seed);
            _recordAtStart = RunRecords.Get(difficulty);
            _ui.Show(_ui.Play);
            StartLevel();
            PlayLog.GameStarted(difficulty, _maze);
        }

        static uint NewSeed()
        {
            unchecked
            {
                return (uint)System.DateTime.UtcNow.Ticks ^ (uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            }
        }

        /// <summary>
        /// Carga el nivel actual de la partida. Las vidas son las que queden; si falta alguna,
        /// el laberinto trae un corazón que se puede recoger por un camino más largo.
        /// </summary>
        void StartLevel()
        {
            _maze = LevelGenerator.Generate(Session.Level, Session.Seed, Session.Lives < GameSession.MaxLives);
            _heartTaken = false;
            LoadMaze();

            RunRecords.Report(Session.Difficulty, Session.Level);
            _ui.Play.SetLevel(Session.Difficulty, Session.Level);
            _ui.Play.SetLives(Session.Lives, false);
            BeginAttempt();
        }

        void LoadMaze()
        {
            _simulation = new TraceSimulation(_maze)
            {
                PointerRadius = _settings.pointerRadius,
                WallHalfWidth = _settings.wallHalfWidth,
                TraceHalfWidth = _settings.traceHalfWidth,
            };

            var view = _ui.Play.Maze;
            view.WallHalfWidth = _settings.wallHalfWidth;
            view.TraceHalfWidth = _settings.traceHalfWidth;
            view.PointerRadius = _settings.pointerRadius;
            _ui.Play.SetMaze(_maze);
        }

        /// <summary>Devuelve el puntero a la entrada, borra el trazo y repite la preparación.</summary>
        void BeginAttempt()
        {
            _simulation.Reset();
            // El corazón recogido no vuelve a aparecer aunque después se choque.
            bool heartWaiting = _maze.HasHeart && !_heartTaken;
            _simulation.Pickup = heartWaiting ? _maze.HeartPosition : (Vector2?)null;
            _turnGate.Reset();
            _visualHead = _simulation.Head;

            var view = _ui.Play.Maze;
            view.HeartVisible = heartWaiting;
            view.SetLiveTrace(_simulation.Corners, _visualHead);
            view.SetPencil(_visualHead, _simulation.Heading.ToAngle(), true);
            view.EntranceSparks = true;

            _ui.Play.ShowModal(PlayModal.None);
            StartCountdown(false);
        }

        void StartCountdown(bool resume)
        {
            State = GameState.Preparing;
            _countdownNumber = 3;
            // La cuenta dura lo mismo en todos los niveles, por grande que sea el mapa: leer
            // el laberinto deprisa es parte del reto de batir el récord.
            _countdownStep = resume ? _settings.resumeCountdownStep : _settings.countdownStep;
            _countdownTimer = _countdownStep;

            _audio.SetPencil(false);
            _ui.Play.SetControlsEnabled(false);
            _ui.Play.SetPauseEnabled(true);
            _ui.Play.SetFooterNote(!resume);
            _ui.Play.SetCountdown("3");
            _audio.Play(Sfx.Tick);
        }

        void BeginPlaying()
        {
            State = GameState.Playing;
            _ui.Play.SetCountdown(null);
            _ui.Play.SetFooterNote(false);
            _ui.Play.SetControlsEnabled(true);
            _ui.Play.Maze.EntranceSparks = false;
            _audio.Play(Sfx.Go);
            _audio.SetPencil(true);
        }

        /// <summary>Gira 90° respecto al avance. Solo tiene efecto durante la partida.</summary>
        public void Turn(bool left)
        {
            if (State != GameState.Playing)
                return;
            // Un segundo giro igual casi simultáneo es un toque doble involuntario, no una jugada.
            if (!_turnGate.TryAccept(left, Time.realtimeSinceStartupAsDouble))
                return;
            if (_simulation.Turn(left))
                _audio.Play(Sfx.Turn, 0.6f);
        }

        public void Pause()
        {
            if (State != GameState.Playing && State != GameState.Preparing)
                return;

            State = GameState.Paused;
            _audio.SetPencil(false);
            _ui.Play.SetCountdown(null);
            _ui.Play.SetControlsEnabled(false);
            _ui.Play.SetAudioToggles(_audio.MusicOn, _audio.SfxOn);
            _ui.Play.ShowModal(PlayModal.Pause);
        }

        public void Resume()
        {
            if (State != GameState.Paused)
                return;

            _ui.Play.ShowModal(PlayModal.None);
            // Siempre hay cuenta regresiva al volver, para no chocar por sorpresa. Si el
            // intento aún no había arrancado se repite la preparación completa.
            StartCountdown(_simulation.DistanceTravelled > 0f);
        }

        public void Retry()
        {
            if (State != GameState.LifeLost)
                return;
            BeginAttempt();
        }

        public void PlayAgain()
        {
            if (State != GameState.GameOver)
                return;
            StartGame(Session.Difficulty);
        }

        public void NextLevel()
        {
            if (State != GameState.Won)
                return;
            // Misma partida: las vidas se conservan.
            Session.AdvanceLevel();
            StartLevel();
        }

        // ---------------------------------------------------------------- bucle

        /// <summary>
        /// Cambia el idioma de todo el juego. Solo se ofrece en la pantalla de inicio, así que
        /// no hay partida que perder: la interfaz se vuelve a construir en el idioma nuevo.
        /// </summary>
        public void ChangeLanguage(Language language)
        {
            if (language == Loc.Current)
                return;
            Loc.Set(language);
            // Se reconstruye en el siguiente fotograma, no dentro del toque del botón que
            // está a punto de desaparecer.
            _ui = null;
        }

        void Update()
        {
            if (_ui == null)
                Initialize();

            _ui.UpdateSafeArea();
            HandleKeyboard();

            // Tiempo real de fotograma. Solo al grabar vídeo a fotogramas fijos (captureFramerate,
            // que en el juego normal vale 0) se usa el paso fijo, para que el movimiento
            // grabado no dependa de lo que tarde en guardarse cada imagen.
            float frameTime = Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime;
            float dt = Mathf.Min(frameTime, MaxFrameTime);

            switch (State)
            {
                case GameState.Preparing:
                    UpdateCountdown(dt);
                    break;
                case GameState.Playing:
                    UpdatePlaying(dt);
                    break;
                case GameState.Crashing:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                        ShowCrashResult();
                    break;
                case GameState.Winning:
                    // El lápiz termina de cruzar la salida antes del aviso de victoria.
                    float glide = Mathf.Min(ExitGlide - _exitGlide, _settings.SpeedFor(Session.Difficulty) * dt);
                    _exitGlide += glide;
                    _visualHead += _maze.ExitHeading.ToVector() * glide;
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                        ShowWin();
                    break;
            }

            if (_ui.Current == _ui.Play && _simulation != null)
            {
                var view = _ui.Play.Maze;
                if (State == GameState.Playing || State == GameState.Winning || State == GameState.Crashing)
                {
                    view.SetLiveTrace(_simulation.Corners, _visualHead);
                    view.SetPencil(_visualHead, _simulation.Heading.ToAngle());
                }

                view.Tick(dt);
            }
        }

        void UpdateCountdown(float dt)
        {
            _countdownTimer -= dt;
            if (_countdownTimer > 0f)
                return;

            _countdownNumber--;
            if (_countdownNumber <= 0)
            {
                BeginPlaying();
                return;
            }

            _countdownTimer += _countdownStep;
            _ui.Play.SetCountdown(_countdownNumber.ToString());
            _audio.Play(Sfx.Tick);
        }

        void UpdatePlaying(float dt)
        {
            var status = _simulation.Advance(_settings.SpeedFor(Session.Difficulty) * dt);
            _visualHead = _simulation.Head;

            if (_simulation.PickupCollected && !_heartTaken)
            {
                // Corazón alcanzado: una vida más, y deja de estar en el mapa.
                _heartTaken = true;
                _simulation.Pickup = null;
                Session.GainLife();
                _audio.Play(Sfx.Go);
                _ui.Play.SetLives(Session.Lives, true);
                _ui.Play.Maze.HeartVisible = false;
                _ui.Play.Maze.Burst(_maze.HeartPosition);
            }

            if (status == TraceStatus.Finished)
            {
                State = GameState.Winning;
                _stateTimer = _settings.winDelay;
                _exitGlide = 0f;
                _audio.SetPencil(false);
                _audio.Play(Sfx.Win);
                _ui.Play.SetControlsEnabled(false);
                _ui.Play.SetPauseEnabled(false);
                _ui.Play.Maze.Burst(_maze.ExitPosition + _maze.ExitHeading.ToVector() * ExitGlide);
                PlayLog.Won(Session.Difficulty, _maze, Session.Lives);
            }
            else if (_simulation.IsCrashed)
            {
                // Un choque detiene el movimiento y descuenta exactamente una vida.
                State = GameState.Crashing;
                _stateTimer = _settings.crashDelay;
                Session.LoseLife();
                _audio.SetPencil(false);
                _audio.Play(Sfx.Crash);
                _ui.Play.SetControlsEnabled(false);
                _ui.Play.SetPauseEnabled(false);
                _ui.Play.SetLives(Session.Lives, true);
                _ui.Play.Maze.Burst(_simulation.Head);
                _ui.Play.Maze.Shake();
                PlayLog.Crashed(Session.Difficulty, _maze, status, _simulation.DistanceTravelled, Session.Lives);
            }
        }

        void ShowCrashResult()
        {
            if (Session.IsOver)
            {
                State = GameState.GameOver;
                _audio.Play(Sfx.GameOver);
                // El récord se fue guardando al llegar a cada nivel; aquí solo se anuncia.
                int record = RunRecords.Get(Session.Difficulty);
                bool newRecord = Session.Level > _recordAtStart && Session.Level > 1;
                _ui.Play.ShowModal(PlayModal.GameOver, 0, Session.Level, record, newRecord);
                PlayLog.GameOver(Session.Difficulty, _maze);
            }
            else
            {
                State = GameState.LifeLost;
                _ui.Play.ShowModal(PlayModal.Crash, Session.Lives);
            }
        }

        void ShowWin()
        {
            State = GameState.Won;
            _ui.Play.ShowModal(PlayModal.Win, Session.Lives, Session.Level);
        }

        // ---------------------------------------------------------------- entrada y ciclo de vida

        void HandleKeyboard()
        {
            // Con el vídeo delante, las teclas son suyas (Escape lo cierra).
            if (_trailerOpen)
                return;

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            // Flechas o A/D: así se juega en la versión web con teclado, y así se prueba en el
            // Editor. Escape es el botón Atrás de Android.
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                Turn(true);
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                Turn(false);
            if (keyboard.escapeKey.wasPressedThisFrame)
                HandleBack();
        }

        void HandleBack()
        {
            // Con la pregunta a la vista, Atrás equivale a «No».
            if (_confirmingHome)
            {
                CancelHome();
                return;
            }

            switch (State)
            {
                case GameState.Home:
#if !UNITY_WEBGL
                    // En la versión web no hay de dónde salir: Quit dejaría la página congelada.
                    Application.Quit();
#endif
                    break;
                case GameState.HowTo:
                    GoHome();
                    break;
                case GameState.Difficulty:
                    GoHome();
                    break;
                case GameState.Playing:
                case GameState.Preparing:
                    Pause();
                    break;
                case GameState.Paused:
                    Resume();
                    break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            // Al pasar a segundo plano la partida se congela sin perder vidas.
            if (paused)
                Pause();
        }

#if !UNITY_EDITOR
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                Pause();
        }
#endif
    }
}
