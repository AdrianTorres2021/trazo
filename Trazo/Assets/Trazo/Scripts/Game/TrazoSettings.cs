using UnityEngine;

namespace Trazo.Game
{
    /// <summary>
    /// Valores ajustables del prototipo. El asset vive en Resources/TrazoSettings para poder
    /// afinarlo desde el Inspector sin tocar código; si falta, se usan estos valores por defecto.
    /// </summary>
    [CreateAssetMenu(fileName = "TrazoSettings", menuName = "Trazo/Ajustes")]
    public sealed class TrazoSettings : ScriptableObject
    {
        [Header("Velocidad del puntero (celdas por segundo)")]
        [Min(0.1f)] public float easySpeed = 1.5f;
        [Min(0.1f)] public float mediumSpeed = 2.3f;
        [Min(0.1f)] public float hardSpeed = 3.2f;

        [Header("Colisiones (en fracción de celda)")]
        [Tooltip("Radio efectivo del puntero: la punta del lápiz, no toda la ilustración.")]
        [Range(0.01f, 0.25f)] public float pointerRadius = 0.06f;
        [Tooltip("Mitad del grosor de las paredes. También define cómo se dibujan.")]
        [Range(0.01f, 0.15f)] public float wallHalfWidth = 0.045f;
        [Tooltip("Mitad del grosor del trazo. También define cómo se dibuja.")]
        [Range(0.01f, 0.15f)] public float traceHalfWidth = 0.028f;

        [Header("Ritmo")]
        [Tooltip("Segundos por número en la cuenta regresiva 3, 2, 1.")]
        [Min(0.1f)] public float countdownStep = 0.8f;
        [Tooltip("Segundos por número al continuar después de una pausa.")]
        [Min(0.1f)] public float resumeCountdownStep = 0.45f;
        [Tooltip("Pausa entre el choque y el aviso, para que se vea dónde ocurrió.")]
        [Min(0f)] public float crashDelay = 0.55f;
        [Tooltip("Pausa entre cruzar la salida y la pantalla de victoria.")]
        [Min(0f)] public float winDelay = 0.6f;

        [Header("Controles")]
        [Tooltip("Segundos en los que se ignora un segundo giro hacia el mismo lado. Filtra el toque fantasma (un dedo que cuenta dos veces); debe quedar por debajo de un toque doble hecho a propósito, unos 0,08 s, o la media vuelta rápida deja de responder.")]
        [Range(0f, 0.3f)] public float turnDebounce = 0.06f;

        [Header("Volumen")]
        [Range(0f, 1f)] public float musicVolume = 0.35f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Range(0f, 1f)] public float pencilVolume = 0.5f;

        public float SpeedFor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return easySpeed;
                case Difficulty.Hard: return hardSpeed;
                default: return mediumSpeed;
            }
        }

        static TrazoSettings _instance;

        public static TrazoSettings Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<TrazoSettings>("TrazoSettings");
                if (_instance == null)
                    _instance = CreateInstance<TrazoSettings>();
                return _instance;
            }
        }
    }
}
