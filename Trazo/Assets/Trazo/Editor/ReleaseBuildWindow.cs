using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Trazo.EditorTools
{
    /// <summary>
    /// Ventana que compila el AAB para Google Play. Pide la contraseña de la clave de firma
    /// (y crea la clave la primera vez) sin guardarla en ningún sitio.
    /// </summary>
    public sealed class ReleaseBuildWindow : EditorWindow
    {
        TextField _version;
        IntegerField _versionCode;
        TextField _password;
        TextField _repeat;
        Label _status;

        [MenuItem("Trazo/Compilar AAB para Google Play")]
        public static void Open()
        {
            var window = GetWindow<ReleaseBuildWindow>(true, "TRAZO · AAB para Google Play");
            window.minSize = new Vector2(440, 330);
            window.Show();
        }

        public void CreateGUI()
        {
            bool hasKey = File.Exists(TrazoBuild.KeystorePath);
            var root = rootVisualElement;
            root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 10;

            root.Add(new HelpBox(
                $"Identificador: {TrazoBuild.Identifier}\n" +
                "Cada subida a Google Play necesita un código de versión mayor que el anterior.",
                HelpBoxMessageType.Info));

            _version = new TextField("Versión") { value = PlayerSettings.bundleVersion };
            _versionCode = new IntegerField("Código de versión") { value = PlayerSettings.Android.bundleVersionCode };
            root.Add(_version);
            root.Add(_versionCode);

            root.Add(new HelpBox(
                hasKey
                    ? $"Clave de firma: {TrazoBuild.KeystorePath}"
                    : $"Aún no hay clave de firma. Se creará en {TrazoBuild.KeystorePath} con la contraseña " +
                      "que elijas. Guarda una copia de ese archivo y apunta la contraseña: hacen falta para " +
                      "firmar todas las actualizaciones.",
                hasKey ? HelpBoxMessageType.None : HelpBoxMessageType.Warning));

            _password = new TextField(hasKey ? "Contraseña" : "Contraseña nueva") { isPasswordField = true };
            root.Add(_password);
            if (!hasKey)
            {
                _repeat = new TextField("Repítela") { isPasswordField = true };
                root.Add(_repeat);
            }

            var build = new Button(Build) { text = hasKey ? "Compilar AAB" : "Crear clave y compilar AAB" };
            build.style.marginTop = 10;
            build.style.height = 28;
            root.Add(build);

            _status = new Label();
            _status.style.whiteSpace = WhiteSpace.Normal;
            _status.style.marginTop = 8;
            root.Add(_status);
        }

        void Build()
        {
            string password = _password.value;
            if (string.IsNullOrWhiteSpace(_version.value))
            {
                _status.text = "Escribe la versión, por ejemplo 1.0.";
                return;
            }
            if (_versionCode.value < 1)
            {
                _status.text = "El código de versión debe ser 1 o mayor.";
                return;
            }

            if (_repeat != null)
            {
                if (password != _repeat.value)
                {
                    _status.text = "Las dos contraseñas no coinciden.";
                    return;
                }

                string problem = TrazoBuild.CreateKeystore(password);
                if (problem != null)
                {
                    _status.text = "No se creó la clave: " + problem;
                    return;
                }
            }
            else if (!TrazoBuild.PasswordOpens(TrazoBuild.KeystorePath, password, out _))
            {
                _status.text = "Esa contraseña no abre la clave de firma.";
                return;
            }

            PlayerSettings.bundleVersion = _version.value.Trim();
            PlayerSettings.Android.bundleVersionCode = _versionCode.value;
            AssetDatabase.SaveAssets();

            Close();
            // La compilación arranca fuera del evento del botón, con la ventana ya cerrada.
            EditorApplication.delayCall += () => Run(password);
        }

        static void Run(string password)
        {
            string path = TrazoBuild.BundlePath;
            string problem = TrazoBuild.BuildRelease(password);
            if (problem != null)
            {
                EditorUtility.DisplayDialog("TRAZO", "No se pudo compilar el AAB: " + problem, "Cerrar");
                return;
            }

            EditorUtility.RevealInFinder(path);
            EditorUtility.DisplayDialog("TRAZO",
                $"AAB listo para subir a Google Play:\n{Path.GetFullPath(path)}", "Cerrar");
        }
    }
}
