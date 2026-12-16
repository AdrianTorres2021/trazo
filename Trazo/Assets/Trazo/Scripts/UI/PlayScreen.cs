using System;
using Trazo.Core;
using Trazo.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    public enum PlayModal
    {
        None,
        Pause,
        Crash,
        GameOver,
        Win,
    }

    /// <summary>
    /// Pantallas 4 a 9: preparación, partida, pausa, vida perdida, fin de partida y laberinto
    /// completado. Comparten la misma cabecera, el mismo mapa y las dos flechas; lo que cambia
    /// es la cuenta regresiva o el aviso superpuesto.
    /// </summary>
    public sealed class PlayScreen : VisualElement
    {
        readonly HeartIcon[] _hearts = new HeartIcon[GameSession.MaxLives];
        readonly Label _levelLabel;
        readonly Label _difficultyLabel;
        readonly Button _pauseButton;
        readonly VisualElement _mapArea;
        readonly Label _exitLabel;
        readonly VisualElement _controls;
        readonly TurnButton _turnLeft;
        readonly TurnButton _turnRight;
        readonly Label _footerNote;

        readonly VisualElement _countdown;
        readonly Label _countdownNumber;

        readonly VisualElement _modalLayer;
        readonly VisualElement _pauseCard;
        readonly VisualElement _crashCard;
        readonly VisualElement _gameOverCard;
        readonly VisualElement _winCard;
        readonly VisualElement _confirmCard;
        readonly Label _confirmBody;
        readonly Label _crashLives;
        readonly Label _winBody;
        Label _gameOverBody;
        Label _gameOverRecord;
        readonly VisualElement _musicToggle;
        readonly VisualElement _sfxToggle;
        readonly VisualElement _pencilToggle;

        // Un toque doble sobre «Volver al inicio» no debe responder también a la pregunta.
        const float ConfirmGuard = 0.35f;
        PlayModal _modal;
        float _confirmShownAt;

        public MazeView Maze { get; }

        public event Action TurnLeftPressed;
        public event Action TurnRightPressed;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        /// <summary>Se pidió volver al inicio; falta la confirmación.</summary>
        public event Action HomeClicked;
        public event Action HomeConfirmed;
        public event Action HomeCancelled;
        public event Action RetryClicked;
        public event Action PlayAgainClicked;
        public event Action ChangeDifficultyClicked;
        public event Action NextLevelClicked;
        public event Action MusicToggled;
        public event Action SfxToggled;
        public event Action PencilToggled;

        public PlayScreen()
        {
            this.WithClass("screen play");

            Add(new LogoView(40f).WithClass("play__logo"));

            // Cabecera unificada: corazones, nivel con su dificultad y pausa en una sola fila.
            var status = Ui.Box("status");
            var hearts = Ui.Passive("row status__hearts");
            for (int i = 0; i < _hearts.Length; i++)
            {
                _hearts[i] = new HeartIcon();
                hearts.Add(_hearts[i]);
            }

            status.Add(hearts);
            status.Add(Ui.Passive("status__divider"));
            var center = Ui.Passive("status__center");
            _levelLabel = Ui.Text(Loc.T("play.level", 1), "pill").In(center);
            _difficultyLabel = Ui.Text("MEDIUM", "status__difficulty").In(center);
            status.Add(center);
            status.Add(Ui.Passive("status__divider"));
            _pauseButton = Ui.IconButton(Glyph.Pause, "pause-button", () => PauseClicked?.Invoke()).In(status);
            Add(status);

            _mapArea = Ui.Passive("map-area");
            Maze = new MazeView();
            Maze.style.position = Position.Absolute;
            _mapArea.Add(Maze);
            _exitLabel = Ui.Text(Loc.T("play.exit"), "exit-label").In(_mapArea);
            Add(_mapArea);
            _mapArea.RegisterCallback<GeometryChangedEvent>(_ => LayoutMap());

            // La cuenta regresiva ocupa el sitio de las flechas, que en esos segundos no
            // responden y se ocultan: así el mapa queda entero a la vista, sin atenuar, para
            // decidir por dónde empezar.
            var controlsZone = Ui.Box("controls-zone");
            _controls = Ui.Box("row controls");
            _turnLeft = TurnButton.Create(true, "turn-button", () => TurnLeftPressed?.Invoke()).In(_controls);
            _turnRight = TurnButton.Create(false, "turn-button", () => TurnRightPressed?.Invoke()).In(_controls);
            controlsZone.Add(_controls);

            _countdown = Ui.Passive("countdown fill");
            var numberRow = Ui.Passive("row row--center");
            numberRow.Add(new Sparks(180f).WithClass("sparks--countdown"));
            _countdownNumber = Ui.Text("3", "countdown__number").In(numberRow);
            numberRow.Add(new Sparks(0f).WithClass("sparks--countdown"));
            _countdown.Add(numberRow);
            _countdown.Add(Ui.Text(Loc.T("play.ready"), "countdown__label"));
            _countdown.Add(new Swoosh().WithClass("swoosh--countdown"));
            controlsZone.Add(_countdown);
            _countdown.SetVisible(false);
            Add(controlsZone);

            var footer = Ui.Passive("row row--center play__footer");
            _footerNote = Ui.Text(Loc.T("play.footer"), "hand").In(footer);
            Add(footer);

            _modalLayer = Ui.Box("modal-layer fill");
            _pauseCard = BuildPauseCard(out _musicToggle, out _sfxToggle, out _pencilToggle);
            _crashCard = BuildCrashCard(out _crashLives);
            _gameOverCard = BuildGameOverCard();
            _winCard = BuildWinCard(out _winBody);
            _confirmCard = BuildConfirmCard(out _confirmBody);
            _modalLayer.Add(_pauseCard);
            _modalLayer.Add(_crashCard);
            _modalLayer.Add(_gameOverCard);
            _modalLayer.Add(_winCard);
            _modalLayer.Add(_confirmCard);
            Add(_modalLayer);
            ShowModal(PlayModal.None);
        }

        // ---------------------------------------------------------------- estado visible

        public void SetMaze(MazeData maze)
        {
            Maze.Maze = maze;
            LayoutMap();
        }

        public void SetLevel(Difficulty difficulty, int level)
        {
            _levelLabel.text = Loc.T("play.level", level);
            _difficultyLabel.text = difficulty.Label();
        }

        /// <summary>Actualiza los tres corazones; el que se pierde o se gana da un pequeño salto.</summary>
        public void SetLives(int lives, bool animate)
        {
            for (int i = 0; i < _hearts.Length; i++)
            {
                bool filled = i < lives;
                if (animate && _hearts[i].Filled != filled)
                    _hearts[i].Pop(filled ? 1.7f : 1.5f, 0.35f);
                _hearts[i].Filled = filled;
            }
        }

        /// <summary>Las flechas solo responden durante la partida.</summary>
        public void SetControlsEnabled(bool enabled)
        {
            _controls.EnableInClassList("controls--disabled", !enabled);
            if (!enabled)
            {
                _turnLeft.ReleaseAll();
                _turnRight.ReleaseAll();
            }
        }

        public void SetPauseEnabled(bool enabled)
        {
            _pauseButton.SetEnabled(enabled);
        }

        /// <summary>Muestra un número de la cuenta regresiva, o la oculta con null.</summary>
        public void SetCountdown(string number)
        {
            bool visible = number != null;
            _countdown.SetVisible(visible);
            _controls.EnableInClassList("controls--countdown", visible);
            if (!visible)
                return;
            _countdownNumber.text = number;
            _countdownNumber.Pop(1.35f, 0.25f);
        }

        public void SetFooterNote(bool visible)
        {
            _footerNote.EnableInClassList("hidden", !visible);
        }

        public void SetAudioToggles(bool musicOn, bool sfxOn)
        {
            ApplyToggle(_musicToggle, musicOn);
            ApplyToggle(_sfxToggle, sfxOn);
        }

        /// <summary>Refleja en la pausa si el lápiz se dibuja o solo se ve el trazo.</summary>
        public void SetPencilToggle(bool pencilShown)
        {
            ApplyToggle(_pencilToggle, pencilShown);
        }

        static void ApplyToggle(VisualElement toggle, bool on)
        {
            toggle.EnableInClassList("toggle--off", !on);
            toggle.Q<GlyphIcon>().Crossed = !on;
        }

        /// <param name="level">Nivel superado (victoria) o alcanzado (fin de partida).</param>
        /// <param name="record">Récord de la dificultad, para el fin de partida.</param>
        public void ShowModal(PlayModal modal, int livesLeft = 0, int level = 0, int record = 0, bool newRecord = false)
        {
            _modal = modal;
            _modalLayer.SetVisible(modal != PlayModal.None);
            _modalLayer.EnableInClassList("modal-layer--dim", modal == PlayModal.Pause || modal == PlayModal.GameOver);
            _pauseCard.SetVisible(modal == PlayModal.Pause);
            _crashCard.SetVisible(modal == PlayModal.Crash);
            _gameOverCard.SetVisible(modal == PlayModal.GameOver);
            _winCard.SetVisible(modal == PlayModal.Win);
            _confirmCard.SetVisible(false);

            switch (modal)
            {
                case PlayModal.Crash:
                    _crashLives.text = livesLeft == 1 ? Loc.T("crash.lives.one") : Loc.T("crash.lives.many", livesLeft);
                    break;
                case PlayModal.GameOver:
                    _gameOverBody.text = Loc.T("over.reached", level);
                    _gameOverRecord.text = newRecord ? Loc.T("over.newrecord") : Loc.T("over.record", record);
                    break;
                case PlayModal.Win:
                    _winBody.text = Loc.T("win.body", level);
                    break;
            }

            PopIn(CardFor(modal));
        }

        /// <summary>
        /// Pregunta «¿Volver al inicio?» en lugar del aviso que hubiera a la vista.
        /// </summary>
        /// <param name="levelAtStake">Nivel de la partida que se perdería, o 0 si ya terminó.</param>
        public void ShowHomeConfirm(int levelAtStake)
        {
            CardFor(_modal)?.SetVisible(false);
            _confirmBody.SetVisible(levelAtStake > 0);
            _confirmBody.text = Loc.T("confirm.body", levelAtStake);
            _confirmCard.SetVisible(true);
            _confirmShownAt = Time.realtimeSinceStartup;
            PopIn(_confirmCard);
        }

        /// <summary>Retira la pregunta y devuelve el aviso que había debajo.</summary>
        public void HideHomeConfirm()
        {
            _confirmCard.SetVisible(false);
            var card = CardFor(_modal);
            card?.SetVisible(true);
            PopIn(card);
        }

        VisualElement CardFor(PlayModal modal)
        {
            switch (modal)
            {
                case PlayModal.Pause: return _pauseCard;
                case PlayModal.Crash: return _crashCard;
                case PlayModal.GameOver: return _gameOverCard;
                case PlayModal.Win: return _winCard;
                default: return null;
            }
        }

        static void PopIn(VisualElement card)
        {
            if (card == null)
                return;

            card.Animate(0.24f, t =>
            {
                float s = Mathf.LerpUnclamped(0.86f, 1f, t);
                card.style.scale = new Scale(new Vector3(s, s, 1f));
                card.style.opacity = Mathf.Clamp01(t * 1.6f);
            }, Ui.OutBack);
        }

        // ---------------------------------------------------------------- disposición

        void LayoutMap()
        {
            var maze = Maze.Maze;
            float width = _mapArea.contentRect.width;
            float height = _mapArea.contentRect.height;
            if (maze == null || float.IsNaN(width) || width < 1f || height < 1f)
                return;

            // El mapa va siempre centrado y cabe entero; MazeLayout decide el tamaño de celda.
            float cell = MazeLayout.CellSize(maze.Cols, maze.Rows, maze.EntranceSide, maze.ExitSide, width, height);

            float mazeWidth = cell * maze.Cols;
            float mazeHeight = cell * maze.Rows;
            float x = (width - mazeWidth) * 0.5f;
            float y = (height - mazeHeight) * 0.5f;

            Maze.style.left = x;
            Maze.style.top = y;
            Maze.style.width = mazeWidth;
            Maze.style.height = mazeHeight;

            // El rótulo va justo detrás de las chispas de la salida; en los laterales, girado.
            Vector2 outward = maze.ExitHeading.ToVector();
            Vector2 center = new Vector2(x, y) + maze.ExitPosition * cell
                             + outward * (MazeLayout.ExitReserve * cell + MazeLayout.ExitLabelThickness * 0.5f);
            _exitLabel.style.width = MazeLayout.ExitLabelLength;
            _exitLabel.style.height = MazeLayout.ExitLabelThickness;
            _exitLabel.style.left = center.x - MazeLayout.ExitLabelLength * 0.5f;
            _exitLabel.style.top = center.y - MazeLayout.ExitLabelThickness * 0.5f;
            float turn = maze.ExitSide == Direction.Right ? 90f : maze.ExitSide == Direction.Left ? -90f : 0f;
            _exitLabel.style.rotate = new Rotate(turn);
        }

        // ---------------------------------------------------------------- avisos

        static VisualElement Card()
        {
            return Ui.Box("modal-card");
        }

        VisualElement BuildPauseCard(out VisualElement musicToggle, out VisualElement sfxToggle,
            out VisualElement pencilToggle)
        {
            var card = Card();
            card.Add(Ui.SparkTitle(Loc.T("pause.title"), "modal-title", out _));
            card.Add(new Swoosh().WithClass("swoosh--modal"));
            card.Add(Ui.Button(Loc.T("pause.resume"), "btn btn-primary", () => ResumeClicked?.Invoke()));
            card.Add(Ui.Button(Loc.T("pause.home"), "btn btn-secondary", () => HomeClicked?.Invoke()));

            var toggles = Ui.Box("row toggles");
            musicToggle = Toggle(Glyph.Music, Loc.T("pause.music"), () => MusicToggled?.Invoke()).In(toggles);
            sfxToggle = Toggle(Glyph.Sound, Loc.T("pause.sfx"), () => SfxToggled?.Invoke()).In(toggles);
            card.Add(toggles);

            // Hay quien prefiere ver solo el trazo: el lápiz se puede ocultar.
            var options = Ui.Box("row toggles toggles--second");
            pencilToggle = Toggle(Glyph.Pencil, Loc.T("pause.pencil"), () => PencilToggled?.Invoke()).In(options);
            card.Add(options);
            return card;
        }

        static VisualElement Toggle(Glyph glyph, string text, Action onClick)
        {
            var toggle = Ui.Box("toggle");
            toggle.Add(new GlyphIcon(glyph));
            toggle.Add(Ui.Text(text, "toggle__label"));
            toggle.RegisterCallback<ClickEvent>(_ => onClick());
            return toggle;
        }

        VisualElement BuildCrashCard(out Label lives)
        {
            var card = Card();
            card.Add(Ui.SparkTitle(Loc.T("crash.title"), "modal-title", out _));
            lives = Ui.Text(Loc.T("crash.lives.many", 2), "modal-body").In(card);
            card.Add(Ui.Text(Loc.T("crash.note"), "hand hand--small"));
            card.Add(new Swoosh().WithClass("swoosh--modal"));
            card.Add(Ui.Button(Loc.T("crash.retry"), "btn btn-primary", () => RetryClicked?.Invoke()));
            return card;
        }

        VisualElement BuildGameOverCard()
        {
            var card = Card();
            card.Add(Ui.SparkTitle(Loc.T("over.title"), "modal-title", out _));
            _gameOverBody = Ui.Text(Loc.T("over.reached", 1), "modal-body").In(card);
            _gameOverRecord = Ui.Text(Loc.T("over.record", 1), "hand hand--small").In(card);
            card.Add(new Swoosh().WithClass("swoosh--modal"));
            card.Add(Ui.Button(Loc.T("over.again"), "btn btn-primary", () => PlayAgainClicked?.Invoke()));
            card.Add(Ui.Button(Loc.T("over.difficulty"), "btn btn-secondary", () => ChangeDifficultyClicked?.Invoke()));
            card.Add(Ui.Button("<u>" + Loc.T("over.home") + "</u>", "btn btn-link", () => HomeClicked?.Invoke()));
            return card;
        }

        VisualElement BuildWinCard(out Label body)
        {
            var card = Card();
            card.Add(Ui.SparkTitle(Loc.T("win.title"), "modal-title", out _));
            body = Ui.Text(Loc.T("win.body", 1), "modal-body").In(card);
            card.Add(new Swoosh().WithClass("swoosh--modal"));
            // Sin «Inicio»: un toque mal dado aquí tiraba la partida entera. Para salir se
            // pasa por la pausa del nivel siguiente, que pregunta antes.
            card.Add(Ui.Button(Loc.T("win.next"), "btn btn-primary", () => NextLevelClicked?.Invoke()));
            return card;
        }

        VisualElement BuildConfirmCard(out Label body)
        {
            var card = Card();
            card.Add(Ui.Text(Loc.T("confirm.title"), "modal-title modal-title--question"));
            body = Ui.Text(Loc.T("confirm.body", 1), "modal-body").In(card);
            card.Add(new Swoosh().WithClass("swoosh--modal"));

            // «No» es el botón destacado: es la respuesta que no pierde nada.
            var answers = Ui.Box("row confirm__answers");
            answers.Add(Ui.Button(Loc.T("confirm.yes"), "btn btn-secondary", () => Answer(HomeConfirmed)));
            answers.Add(Ui.Button(Loc.T("confirm.no"), "btn btn-primary", () => Answer(HomeCancelled)));
            card.Add(answers);
            return card;
        }

        void Answer(Action answer)
        {
            if (Time.realtimeSinceStartup - _confirmShownAt >= ConfirmGuard)
                answer?.Invoke();
        }
    }
}
