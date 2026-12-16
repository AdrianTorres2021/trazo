using System.Runtime.InteropServices;
using UnityEngine;

namespace Trazo.Game
{
    /// <summary>
    /// Reproduce el tráiler del juego. Solo existe en la versión web: el vídeo es un archivo
    /// más del sitio y lo muestra la propia página, por encima del juego (la función está en
    /// la plantilla, Assets/WebGLTemplates/Trazo/index.html). En Android no se incluye para no
    /// engordar la descarga.
    /// </summary>
    public static class TrailerPlayer
    {
        /// <summary>
        /// Si hay tráiler que ofrecer. En el Editor también, para poder ver el botón de la
        /// portada sin compilar la versión web; ahí pulsarlo no reproduce nada.
        /// </summary>
        public static bool Available => Application.platform == RuntimePlatform.WebGLPlayer || Application.isEditor;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int TrazoOpenTrailer(string language, string receiver, string method);
#endif

        /// <summary>
        /// Abre el vídeo en el idioma dado («es» o «en»). Al cerrarlo, la página avisa al
        /// objeto <paramref name="receiver"/> llamando a su método <paramref name="method"/>.
        /// Devuelve false si no se pudo abrir, y entonces no habrá aviso.
        /// </summary>
        public static bool Open(string language, string receiver, string method)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return TrazoOpenTrailer(language, receiver, method) != 0;
#else
            Debug.Log($"TRAZO: el tráiler ({language}) solo se reproduce en la versión web.");
            return false;
#endif
        }
    }
}
