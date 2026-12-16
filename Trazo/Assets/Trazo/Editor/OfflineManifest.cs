#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace Trazo.EditorTools
{
    /// <summary>
    /// TRAZO no usa la red, pero Unity añade el permiso de Internet al detectar que algún
    /// paquete podría usarla. En la versión de Google Play se retira, para que la ficha diga
    /// la verdad: el juego no pide ningún permiso. El APK de pruebas lo conserva, porque las
    /// herramientas de depuración de Unity sí lo necesitan.
    /// </summary>
    sealed class OfflineManifest : IPostGenerateGradleAndroidProject
    {
        const string Marker =
            "  <uses-permission android:name=\"android.permission.INTERNET\" tools:node=\"remove\" />\n";
        const string End = "</manifest>";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            // El manifiesto de «launcher» manda sobre los demás, así que su marca de retirada
            // vale venga de donde venga el permiso.
            string path = Path.Combine(unityLibraryPath, "..", "launcher", "src", "main", "AndroidManifest.xml");
            string manifest = File.ReadAllText(path);

            // Unity reutiliza el proyecto de Gradle entre compilaciones: la marca se quita
            // siempre y solo se vuelve a poner en la versión de publicación.
            string updated = manifest.Replace(Marker, string.Empty);
            if (TrazoBuild.Offline)
            {
                int end = updated.LastIndexOf(End, System.StringComparison.Ordinal);
                if (end < 0 || !updated.Contains("xmlns:tools"))
                    throw new UnityEditor.Build.BuildFailedException(
                        "TRAZO: el manifiesto de Android no tiene la forma esperada; no se pudo retirar el permiso de Internet.");
                updated = updated.Insert(end, Marker);
            }

            if (updated != manifest)
                File.WriteAllText(path, updated);
        }
    }
}
#endif
