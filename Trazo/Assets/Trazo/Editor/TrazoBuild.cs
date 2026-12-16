using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Trazo.EditorTools
{
    /// <summary>
    /// Compila TRAZO para Android (un APK de pruebas para instalar por USB y el AAB firmado
    /// que se sube a Google Play) y la versión web que se publica como sitio estático.
    /// </summary>
    public static class TrazoBuild
    {
        /// <summary>Identificador en Google Play. No se puede cambiar tras la primera subida.</summary>
        public const string Identifier = "com.trazo.game";

        // El APK de pruebas lleva otro identificador y otro nombre para convivir en el mismo
        // teléfono con la versión instalada desde Google Play, que va firmada con otra clave.
        public const string DevIdentifier = Identifier + ".dev";
        const string DevNameSuffix = " dev";

        public const string ApkPath = "Builds/Android/Trazo.apk";
        public const string KeyAlias = "trazo";

        /// <summary>
        /// Carpeta de la versión web: lo que hay dentro es el sitio que se publica. Está en la
        /// raíz del repositorio (web/) y sí va a git, porque Vercel publica lo que encuentra ahí
        /// en cada push; no puede compilar Unity por su cuenta.
        /// </summary>
        public const string WebPath = "../web";

        /// <summary>La página que aloja el juego está en Assets/WebGLTemplates/Trazo.</summary>
        const string WebTemplate = "PROJECT:Trazo";

        /// <summary>Variable de entorno con la contraseña de la clave, para compilar sin ventana.</summary>
        public const string PasswordVariable = "TRAZO_KEYSTORE_PASS";

        /// <summary>Variable de entorno opcional con otra ruta para la clave de firma.</summary>
        public const string KeystoreVariable = "TRAZO_KEYSTORE";

        public const int MinPasswordLength = 6;

        const string Scene = "Assets/Trazo/Scenes/Trazo.unity";

        /// <summary>Verdadero mientras se compila la versión de Google Play, que va sin permiso de Internet.</summary>
        internal static bool Offline { get; private set; }

        /// <summary>La clave vive fuera del proyecto de Unity, en una carpeta que git ignora.</summary>
        public static string KeystorePath
        {
            get
            {
                string custom = Environment.GetEnvironmentVariable(KeystoreVariable);
                if (!string.IsNullOrEmpty(custom))
                    return Path.GetFullPath(custom);
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "firma", "trazo-upload.keystore"));
            }
        }

        public static string BundlePath =>
            $"Builds/Android/Trazo-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab";

        [MenuItem("Trazo/Compilar APK de pruebas")]
        public static void BuildAndroid()
        {
            string productName = PlayerSettings.productName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DevIdentifier);
            PlayerSettings.productName = productName + DevNameSuffix;
            // El APK de pruebas va con la firma de depuración, nunca con la clave de Google Play.
            PlayerSettings.Android.useCustomKeystore = false;

            BuildReport report;
            try
            {
                report = Build(ApkPath, bundle: false, BuildOptions.Development);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Identifier);
                PlayerSettings.productName = productName;
            }

            Finish(report, ApkPath);
        }

        /// <summary>
        /// Compila el AAB desde la línea de comandos. La contraseña de la clave llega en la
        /// variable de entorno <see cref="PasswordVariable"/>; desde el Editor es más cómodo
        /// el menú «Trazo/Compilar AAB para Google Play», que la pide en una ventana.
        /// </summary>
        public static void BuildRelease()
        {
            string problem = BuildRelease(Environment.GetEnvironmentVariable(PasswordVariable));
            if (problem == null)
                return;

            Debug.LogError("TRAZO: " + problem);
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        /// <summary>Compila el AAB firmado. Devuelve null si salió bien, o el motivo del fallo.</summary>
        public static string BuildRelease(string password)
        {
            string keystore = KeystorePath;
            if (!File.Exists(keystore))
                return $"no hay clave de firma en {keystore}. Créala desde «Trazo/Compilar AAB para Google Play».";
            if (string.IsNullOrEmpty(password))
                return $"falta la contraseña de la clave (variable de entorno {PasswordVariable}).";
            if (!PasswordOpens(keystore, password, out string detail))
                return "la contraseña no abre la clave de firma. " + detail;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Identifier);
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = password;
            PlayerSettings.Android.keyaliasName = KeyAlias;
            PlayerSettings.Android.keyaliasPass = password;
#if UNITY_ANDROID
            // Tabla de símbolos dentro del AAB: Google Play la usa para descifrar los cierres.
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
#endif

            string path = BundlePath;
            BuildReport report;
            Offline = true;
            try
            {
                report = Build(path, bundle: true, BuildOptions.None);
            }
            finally
            {
                Offline = false;
                // Ni la ruta de la clave ni su contraseña se quedan en los ajustes del proyecto.
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;
                PlayerSettings.Android.keystoreName = string.Empty;
                PlayerSettings.Android.keyaliasName = string.Empty;
                PlayerSettings.Android.useCustomKeystore = false;
                // Unity guarda los ajustes en disco al compilar: se vuelven a guardar ya limpios.
                AssetDatabase.SaveAssets();
            }

            return Finish(report, path)
                ? null
                : $"la compilación falló ({report.summary.result}, {report.summary.totalErrors} errores).";
        }

        /// <summary>
        /// Compila la versión web en <see cref="WebPath"/>: una carpeta con index.html lista para
        /// subir a cualquier alojamiento de sitios estáticos (Vercel, por ejemplo).
        /// </summary>
        [MenuItem("Trazo/Compilar versión web")]
        public static void BuildWeb()
        {
            ApplyWebSettings();

            // Los archivos de Build/ llevan un hash en el nombre: sin borrar los anteriores se
            // irían acumulando. El resto de la carpeta se conserva (por ejemplo .vercel/, que
            // recuerda a qué proyecto de Vercel se sube).
            string buildFolder = Path.Combine(WebPath, "Build");
            if (Directory.Exists(buildFolder))
                Directory.Delete(buildFolder, true);
            Directory.CreateDirectory(WebPath);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = WebPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                // Compilar para web deja el Editor en esa plataforma, y el AAB de Google Play
                // necesita que esté en Android: se devuelve a donde estaba.
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"TRAZO: la compilación web falló ({summary.result}, {summary.totalErrors} errores).");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            long bytes = 0;
            foreach (string file in Directory.GetFiles(WebPath, "*", SearchOption.AllDirectories))
            {
                if (!file.Contains(".vercel"))
                    bytes += new FileInfo(file).Length;
            }

            Debug.Log($"TRAZO: versión web compilada en {WebPath} ({bytes / (1024f * 1024f):0.0} MB).");
        }

        /// <summary>
        /// Ajustes de la versión web. Solo afectan a esa plataforma; los de Android no cambian.
        /// </summary>
        static void ApplyWebSettings()
        {
            NamedBuildTarget web = NamedBuildTarget.WebGL;

            PlayerSettings.WebGL.template = WebTemplate;
            // Brotli es lo que menos pesa. Con el descompresor incluido el juego carga en
            // cualquier alojamiento sin configurar cabeceras: Vercel vuelve a comprimir los
            // archivos que se le entregan ya comprimidos si se anuncian con Content-Encoding.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Con el hash en el nombre, el navegador puede guardar los archivos para siempre:
            // una versión nueva tiene nombres nuevos.
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;

            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
            // Optimizar el WebAssembly por tamaño. Este ajuste se guarda en Library/, no en el
            // proyecto, así que se aplica en cada compilación. Va por nombre y no con
            // UnityEditor.WebGL.UserBuildSettings.codeOptimization porque esa clase solo existe
            // con el Editor ya en la plataforma web, y el menú se usa desde Android.
            EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "DiskSizeLTO");
        }

        /// <summary>Crea la clave de subida. Devuelve null si salió bien, o el motivo del fallo.</summary>
        public static string CreateKeystore(string password)
        {
            string keystore = KeystorePath;
            if (File.Exists(keystore))
                return $"ya existe una clave en {keystore}; no se sobrescribe.";
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                return $"la contraseña debe tener al menos {MinPasswordLength} caracteres.";

            Directory.CreateDirectory(Path.GetDirectoryName(keystore));
            // 10 000 días: Google Play exige que la clave no caduque antes de 2033.
            string arguments =
                $"-genkeypair -keystore \"{keystore}\" -storetype PKCS12 -alias {KeyAlias} " +
                "-keyalg RSA -keysize 2048 -validity 10000 -dname \"CN=Trazo\" " +
                $"-storepass:env {PasswordVariable} -keypass:env {PasswordVariable}";

            bool created = RunKeytool(arguments, password, out string output) && File.Exists(keystore);
            return created ? null : "keytool no pudo crear la clave. " + output;
        }

        public static bool PasswordOpens(string keystore, string password, out string detail)
        {
            string arguments = $"-list -keystore \"{keystore}\" -alias {KeyAlias} -storepass:env {PasswordVariable}";
            return RunKeytool(arguments, password, out detail);
        }

        static BuildReport Build(string path, bool bundle, BuildOptions buildOptions)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorUserBuildSettings.buildAppBundle = bundle;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions,
            };
            return BuildPipeline.BuildPlayer(options);
        }

        static bool Finish(BuildReport report, string path)
        {
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                float megabytes = new FileInfo(path).Length / (1024f * 1024f);
                Debug.Log($"TRAZO: compilado {path} ({megabytes:0.0} MB).");
                return true;
            }

            Debug.LogError($"TRAZO: la compilación falló ({summary.result}, {summary.totalErrors} errores).");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            return false;
        }

        // La contraseña viaja en una variable de entorno del proceso hijo, nunca en la línea
        // de comandos, donde quedaría a la vista de otros programas.
        static bool RunKeytool(string arguments, string password, out string output)
        {
            var info = new ProcessStartInfo(KeytoolPath, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.EnvironmentVariables[PasswordVariable] = password;

            try
            {
                using (var process = Process.Start(info))
                {
                    string errors = process.StandardError.ReadToEnd();
                    string text = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    output = (text + " " + errors).Trim();
                    return process.ExitCode == 0;
                }
            }
            catch (Exception exception)
            {
                output = $"No se pudo ejecutar {KeytoolPath}: {exception.Message}";
                return false;
            }
        }

        static string KeytoolPath
        {
            get
            {
#if UNITY_ANDROID
                string jdk = UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath;
#else
                string jdk = Environment.GetEnvironmentVariable("JAVA_HOME") ?? string.Empty;
#endif
                string name = Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool";
                return Path.Combine(jdk, "bin", name);
            }
        }
    }
}
