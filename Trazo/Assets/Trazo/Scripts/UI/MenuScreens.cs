using System;
using System.Collections.Generic;
using Trazo.Core;
using Trazo.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.UI
{
    /// <summary>Pantalla 1 · Inicio.</summary>
    public sealed class HomeScreen : VisualElement
    {
        public event Action PlayClicked;
        public event Action HowToClicked;
        public event Action<Language> LanguageChosen;
        public event Action TrailerClicked;

        public HomeScreen(MazeData illustration)
        {
            this.WithClass("screen home");

            Add(Ui.Passive("spacer"));

            var art = new MazeView { Maze = illustration, EntranceSparks = true, PencilLength = 1.25f };
            art.WithClass("home__maze");
            art.SetStaticTrace(Ui.IllustrationTrace(illustration, 5));
            art.SetPencil(illustration.StartPosition, 90f, true);

            // Donde hay tráiler que enseñar (la versión web), el laberinto lo ofrece al
            // pasar el ratón por encima.
            if (TrailerPlayer.Available)
                Add(new TrailerTeaser(art, () => TrailerClicked?.Invoke()));
            else
                Add(art);

            Add(new LogoView(80f).WithClass("home__logo"));
            Add(Ui.Text(Loc.T("home.tagline"), "home__tagline"));

            var playRow = Ui.Passive("row row--center home__play");
            playRow.Add(new Sparks(180f).WithClass("sparks--button"));
            playRow.Add(Ui.Button(Loc.T("home.play"), "btn btn-primary btn--big", () => PlayClicked?.Invoke()));
            playRow.Add(new Sparks(0f).WithClass("sparks--button"));
            Add(playRow);

            Add(Ui.Button(Loc.T("home.howto"), "btn btn-secondary home__howto", () => HowToClicked?.Invoke()));

            var note = Ui.Passive("hand-note hand-note--tilted");
            var noteRow = Ui.Passive("row row--center");
            noteRow.Add(new Sparks(180f).WithClass("sparks--note"));
            noteRow.Add(Ui.Text(Loc.T("home.note"), "hand"));
            noteRow.Add(new Sparks(0f).WithClass("sparks--note"));
            note.Add(noteRow);
            note.Add(new Swoosh().WithClass("swoosh--note"));
            Add(note);

            Add(Ui.Passive("spacer"));

            // Selector de idioma, en la esquina: cada uno con su nombre en su propio idioma.
            var languages = Ui.Box("row language-switch");
            foreach (Language language in Enum.GetValues(typeof(Language)))
            {
                var choice = language;
                var button = Ui.Button(Loc.NativeNames[(int)language], "language", () => LanguageChosen?.Invoke(choice));
                button.EnableInClassList("language--active", language == Loc.Current);
                languages.Add(button);
            }

            Add(languages);
        }
    }

    /// <summary>
    /// El laberinto de la portada con un botón de reproducir encima. El botón solo aparece
    /// mientras el ratón está sobre el laberinto; con el dedo, que no tiene «encima», el primer
    /// toque lo enseña unos segundos y el segundo lo pulsa.
    /// </summary>
    public sealed class TrailerTeaser : VisualElement
    {
        const long TouchVisibleMs = 3500;
        const float PulseSeconds = 1.5f;

        readonly VisualElement _art;
        readonly Button _button;
        readonly VisualElement _ring;
        readonly IVisualElementScheduledItem _pulse;
        IVisualElementScheduledItem _autoHide;
        float _pulseStart;
        bool _shown;

        public TrailerTeaser(VisualElement art, Action onPlay)
        {
            this.WithClass("home__maze trailer-teaser");

            _art = art;
            art.RemoveFromClassList("home__maze");
            art.AddToClassList("trailer-teaser__art");
            art.pickingMode = PickingMode.Ignore;
            Add(art);

            var center = Ui.Passive("trailer-teaser__center fill");
            Add(center);

            _ring = Ui.Passive("trailer-play__ring").In(center);

            // Sin el clic de menú: lo que suena a continuación es el vídeo.
            _button = new Button(() =>
            {
                Hide();
                onPlay?.Invoke();
            })
            { focusable = false, pickingMode = PickingMode.Ignore };
            _button.WithClass("trailer-play");
            _button.Add(new GlyphIcon(Glyph.Play));
            center.Add(_button);

            _pulse = schedule.Execute(UpdatePulse).Every(16);
            _pulse.Pause();

            RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (IsMouse(evt.pointerType))
                    Show();
            });
            // También al moverse: tras cerrar el vídeo el ratón puede seguir encima sin que
            // llegue un «entrar» nuevo.
            RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (IsMouse(evt.pointerType))
                    Show();
            });
            RegisterCallback<PointerLeaveEvent>(evt =>
            {
                if (IsMouse(evt.pointerType))
                    Hide();
            });
            RegisterCallback<PointerDownEvent>(evt =>
            {
                if (IsMouse(evt.pointerType))
                    return;
                Show();
                _autoHide?.Pause();
                _autoHide = schedule.Execute(Hide).StartingIn(TouchVisibleMs);
            });
            // Al salir de la portada no debe quedarse a la vista para la vuelta.
            RegisterCallback<DetachFromPanelEvent>(_ => Hide());
        }

        static bool IsMouse(string pointerType)
        {
            return pointerType == UnityEngine.UIElements.PointerType.mouse;
        }

        void Show()
        {
            if (_shown)
                return;
            _shown = true;
            _button.pickingMode = PickingMode.Position;
            EnableInClassList("trailer-teaser--on", true);
            _pulseStart = Time.realtimeSinceStartup;
            _pulse.Resume();
        }

        void Hide()
        {
            if (!_shown)
                return;
            _shown = false;
            _autoHide?.Pause();
            _button.pickingMode = PickingMode.Ignore;
            EnableInClassList("trailer-teaser--on", false);
            _pulse.Pause();
            _ring.style.opacity = 0f;
        }

        /// <summary>Un aro que sale del botón y se desvanece, una y otra vez.</summary>
        void UpdatePulse()
        {
            float t = Mathf.Repeat((Time.realtimeSinceStartup - _pulseStart) / PulseSeconds, 1f);
            float s = Mathf.Lerp(1f, 1.75f, Ui.OutCubic(t));
            _ring.style.scale = new Scale(new Vector3(s, s, 1f));
            _ring.style.opacity = 0.55f * (1f - t);
        }
    }

    /// <summary>Pantalla 2 · Dificultad.</summary>
    public sealed class DifficultyScreen : VisualElement
    {
        readonly VisualElement[] _cards = new VisualElement[3];
        readonly Label[] _levels = new Label[3];
        Difficulty _selected = Difficulty.Medium;

        public event Action BackClicked;
        public event Action<Difficulty> StartClicked;

        public Difficulty Selected
        {
            get => _selected;
            set
            {
                _selected = value;
                for (int i = 0; i < _cards.Length; i++)
                    _cards[i].EnableInClassList("card--selected", i == (int)value);
            }
        }

        /// <summary>Récord de cada dificultad: el nivel más alto alcanzado, o 0 si no se ha jugado.</summary>
        public void SetRecords(int easy, int medium, int hard)
        {
            _levels[0].text = easy > 0 ? easy.ToString() : "–";
            _levels[1].text = medium > 0 ? medium.ToString() : "–";
            _levels[2].text = hard > 0 ? hard.ToString() : "–";
        }

        public DifficultyScreen()
        {
            this.WithClass("screen");

            Add(Ui.IconButton(Glyph.Back, "back-button", () => BackClicked?.Invoke()));

            var title = Ui.Passive("title-block title-block--top");
            var titleRow = Ui.Passive("row row--center");
            titleRow.Add(Ui.Text(Loc.T("difficulty.title"), "title"));
            titleRow.Add(new Sparks(-45f).WithClass("sparks--corner"));
            title.Add(titleRow);
            title.Add(new Swoosh().WithClass("swoosh--title"));
            Add(title);

            Add(Ui.Passive("spacer"));

            for (int i = 0; i < 3; i++)
            {
                var difficulty = (Difficulty)i;
                var card = Ui.Box("card");
                card.Add(new DifficultyIcon(difficulty));
                card.Add(Ui.Passive("card__divider"));
                var text = Ui.Passive("card__text");
                text.Add(Ui.Text(difficulty.Label(), "card__name"));
                text.Add(Ui.Text(difficulty.SpeedLabel(), "card__speed"));
                card.Add(text);
                var level = Ui.Passive("card__level");
                level.Add(Ui.Text(Loc.T("difficulty.record"), "card__level-caption"));
                _levels[i] = Ui.Text("1", "card__level-number").In(level);
                card.Add(level);
                card.RegisterCallback<ClickEvent>(_ =>
                {
                    if (_selected != difficulty)
                        Ui.ClickFeedback?.Invoke();
                    Selected = difficulty;
                });
                _cards[i] = card;
                Add(card);
            }

            Add(Ui.Passive("spacer"));

            var note = Ui.Passive("hand-note");
            var noteRow = Ui.Passive("row row--center");
            noteRow.Add(new Sparks(180f).WithClass("sparks--note"));
            noteRow.Add(Ui.Text(Loc.T("difficulty.note"), "hand"));
            noteRow.Add(new Sparks(0f).WithClass("sparks--note"));
            note.Add(noteRow);
            note.Add(new Swoosh().WithClass("swoosh--note"));
            Add(note);

            Add(Ui.Passive("spacer"));

            Add(Ui.Button(Loc.T("difficulty.start"), "btn btn-primary btn--big", () => StartClicked?.Invoke(_selected)));

            Selected = _selected;
        }
    }

    /// <summary>Pantalla 3 · Cómo jugar.</summary>
    public sealed class HowToScreen : VisualElement
    {
        public event Action BackClicked;

        public HowToScreen(MazeData illustration)
        {
            this.WithClass("screen");

            Add(Ui.IconButton(Glyph.Back, "back-button", () => BackClicked?.Invoke()));

            var title = Ui.Passive("title-block title-block--top");
            var titleRow = Ui.Passive("row row--center");
            titleRow.Add(Ui.Text(Loc.T("howto.title"), "title"));
            titleRow.Add(new Sparks(-45f).WithClass("sparks--corner"));
            title.Add(titleRow);
            title.Add(new Swoosh().WithClass("swoosh--title"));
            Add(title);

            var hearts = Ui.Passive("row row--center howto__hearts");
            hearts.Add(new Sparks(180f).WithClass("sparks--note"));
            for (int i = 0; i < GameSession.MaxLives; i++)
                hearts.Add(new HeartIcon().WithClass("heart--big"));
            hearts.Add(new Sparks(0f).WithClass("sparks--note"));
            Add(hearts);

            // El lápiz se muestra a mitad de recorrido, con el trazo que ya dejó.
            var art = new MazeView { Maze = illustration, ExitSparks = false, PencilLength = 1.25f };
            art.WithClass("howto__maze");
            var trace = Ui.IllustrationTrace(illustration, 9);
            art.SetStaticTrace(trace);
            Vector2 tip = trace[trace.Count - 1];
            Vector2 before = trace.Count > 1 ? trace[trace.Count - 2] : tip + Vector2.up;
            Vector2 heading = (tip - before).normalized;
            art.SetPencil(tip, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg, true);
            Add(art);

            var arrows = Ui.Passive("row howto__arrows");
            arrows.Add(TurnButton.Create(true, "turn-button turn-button--demo", null));
            arrows.Add(TurnButton.Create(false, "turn-button turn-button--demo", null));
            Add(arrows);

            // En un navegador de ordenador lo natural es el teclado; en el teléfono, las flechas.
            bool keyboard = Application.platform == RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform;
            Add(Ui.Text(Loc.T(keyboard ? "howto.text.keys" : "howto.text"), "howto__text"));

            var note = Ui.Passive("hand-note");
            var noteRow = Ui.Passive("row row--center");
            noteRow.Add(new Sparks(180f).WithClass("sparks--note"));
            noteRow.Add(Ui.Text(Loc.T("howto.note"), "hand"));
            noteRow.Add(new Sparks(0f).WithClass("sparks--note"));
            note.Add(noteRow);
            note.Add(new Swoosh().WithClass("swoosh--note"));
            Add(note);

            Add(Ui.Passive("spacer"));

            Add(Ui.Button(Loc.T("howto.ok"), "btn btn-primary btn--big", () => BackClicked?.Invoke()));
        }
    }

    /// <summary>Botón de giro: icono de flecha y etiqueta. Responde al tocar, no al soltar.</summary>
    /// <summary>
    /// Flecha de giro. Un toque produce un único giro: mantener pulsado no lo repite, y mientras
    /// haya un dedo sobre el botón los contactos adicionales (la yema que se apoya después de la
    /// punta, un segundo dedo) no cuentan como toques nuevos.
    /// </summary>
    public sealed class TurnButton : VisualElement
    {
        const string PressedClass = "turn-button--pressed";

        readonly HashSet<int> _held = new HashSet<int>();
        readonly Action _onPress;

        public static TurnButton Create(bool left, string classes, Action onPress)
        {
            return new TurnButton(left, classes, onPress);
        }

        TurnButton(bool left, string classes, Action onPress)
        {
            this.WithClass(classes);
            Add(new GlyphIcon(left ? Glyph.TurnLeft : Glyph.TurnRight));
            Add(Ui.Text(Loc.T(left ? "play.left" : "play.right"), "turn-button__label"));

            _onPress = onPress;
            if (onPress == null)
            {
                pickingMode = PickingMode.Ignore;
                return;
            }

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerUpEvent>(evt => Release(evt.pointerId));
            RegisterCallback<PointerCancelEvent>(evt => Release(evt.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(evt => Release(evt.pointerId));
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            evt.StopPropagation();

            bool alreadyHeld = _held.Count > 0;
            if (_held.Add(evt.pointerId))
            {
                // Con la captura, el botón se entera de que el dedo se levanta aunque lo haga fuera.
                this.CapturePointer(evt.pointerId);
            }

            if (alreadyHeld)
                return;

            AddToClassList(PressedClass);
            _onPress();
        }

        void Release(int pointerId)
        {
            if (!_held.Remove(pointerId))
                return;
            if (this.HasPointerCapture(pointerId))
                this.ReleasePointer(pointerId);
            if (_held.Count == 0)
                RemoveFromClassList(PressedClass);
        }

        /// <summary>Olvida los dedos apoyados. Se llama al desactivar los controles.</summary>
        public void ReleaseAll()
        {
            if (_held.Count == 0)
                return;

            var pointers = new List<int>(_held);
            _held.Clear();
            foreach (int pointerId in pointers)
            {
                if (this.HasPointerCapture(pointerId))
                    this.ReleasePointer(pointerId);
            }

            RemoveFromClassList(PressedClass);
        }
    }
}
