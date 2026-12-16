using Trazo.Game;
using UnityEngine;

namespace Trazo.Audio
{
    /// <summary>
    /// Reproduce la música, el roce del lápiz y los efectos a partir de archivos incluidos en
    /// Resources/Audio. Música y efectos se silencian por separado y la preferencia se guarda
    /// entre sesiones. Para sustituir un sonido basta con reemplazar su archivo.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const string MusicKey = "trazo.music";
        const string SfxKey = "trazo.sfx";
        const float PencilFadeSeconds = 0.07f;

        static readonly string[] SfxFiles =
        {
            "ui_click", "countdown_tick", "countdown_go", "turn", "crash", "win", "game_over",
        };

        AudioSource _music;
        AudioSource _pencil;
        AudioSource _sfx;
        AudioClip[] _clips;
        TrazoSettings _settings;
        bool _pencilActive;
        bool _pencilStarted;
        float _pencilGain;
        bool _initialized;

        public bool MusicOn { get; private set; }
        public bool SfxOn { get; private set; }

        // OnEnable y no Awake: tras una recarga de scripts en modo Play solo se repite OnEnable.
        void OnEnable()
        {
            if (_initialized)
                return;
            _initialized = true;

            _settings = TrazoSettings.Instance;
            MusicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            SfxOn = PlayerPrefs.GetInt(SfxKey, 1) == 1;

            _music = CreateSource("Musica", true);
            _pencil = CreateSource("Lapiz", true);
            _sfx = CreateSource("Efectos", false);

            _music.clip = Resources.Load<AudioClip>("Audio/music_loop");
            _pencil.clip = Resources.Load<AudioClip>("Audio/pencil_loop");
            _pencil.volume = 0f;

            _clips = new AudioClip[SfxFiles.Length];
            for (int i = 0; i < SfxFiles.Length; i++)
            {
                _clips[i] = Resources.Load<AudioClip>("Audio/" + SfxFiles[i]);
                if (_clips[i] == null)
                    Debug.LogWarning($"TRAZO: falta el sonido Resources/Audio/{SfxFiles[i]}.");
            }

            ApplyMusic();
        }

        AudioSource CreateSource(string sourceName, bool loop)
        {
            // Si la fuente ya existe (recarga de scripts) se reutiliza en vez de duplicarla.
            var existing = transform.Find(sourceName);
            GameObject child = existing != null ? existing.gameObject : new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.GetComponent<AudioSource>();
            if (source == null)
                source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        void Update()
        {
            // El roce sube y baja con un fundido corto: cortar el bucle en seco hace clic.
            float target = _pencilActive && SfxOn ? _settings.pencilVolume * _settings.sfxVolume : 0f;
            if (!Mathf.Approximately(_pencilGain, target))
            {
                float rate = Mathf.Max(_settings.pencilVolume, 0.01f) / PencilFadeSeconds;
                _pencilGain = Mathf.MoveTowards(_pencilGain, target, rate * Time.unscaledDeltaTime);
                _pencil.volume = _pencilGain;
            }

            if (_pencil.clip == null)
                return;

            if (_pencilGain > 0f && !_pencil.isPlaying)
            {
                // Se reanuda donde quedó: girar o pausar no reinicia el bucle.
                if (_pencilStarted)
                    _pencil.UnPause();
                else
                    _pencil.Play();
                _pencilStarted = true;
            }
            else if (_pencilGain <= 0f && _pencil.isPlaying)
            {
                _pencil.Pause();
            }
        }

        /// <summary>Activa el roce del lápiz mientras el puntero avanza.</summary>
        public void SetPencil(bool active)
        {
            _pencilActive = active;
        }

        public void Play(Sfx sfx, float volumeScale = 1f)
        {
            if (!SfxOn)
                return;
            var clip = _clips[(int)sfx];
            if (clip != null)
                _sfx.PlayOneShot(clip, _settings.sfxVolume * volumeScale);
        }

        public void SetMusicOn(bool on)
        {
            MusicOn = on;
            PlayerPrefs.SetInt(MusicKey, on ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMusic();
        }

        public void SetSfxOn(bool on)
        {
            SfxOn = on;
            PlayerPrefs.SetInt(SfxKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ApplyMusic()
        {
            if (_music.clip == null)
                return;

            _music.volume = _settings.musicVolume;
            if (MusicOn && !_music.isPlaying)
                _music.Play();
            else if (!MusicOn && _music.isPlaying)
                _music.Pause();
        }
    }
}
