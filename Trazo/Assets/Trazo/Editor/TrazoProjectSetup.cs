using System.IO;
using Trazo.Audio;
using Trazo.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Trazo.EditorTools
{
    /// <summary>
    /// Deja el proyecto listo para jugar: panel de interfaz, ajustes, escena principal y
    /// configuración de Android. Se puede volver a ejecutar sin duplicar nada.
    /// </summary>
    public static class TrazoProjectSetup
    {
        const string Root = "Assets/Trazo";
        const string ScenePath = Root + "/Scenes/Trazo.unity";
        const string PanelPath = Root + "/UI/TrazoPanelSettings.asset";
        const string ThemePath = Root + "/UI/TrazoTheme.tss";
        const string SettingsPath = Root + "/Resources/TrazoSettings.asset";
        const string IconPath = Root + "/Icon/trazo_icon.png";

        [MenuItem("Trazo/Configurar proyecto")]
        public static void Run()
        {
            var panel = EnsurePanelSettings();
            EnsureSettingsAsset();
            ConfigureAudioImport();
            BuildScene(panel);
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("TRAZO: proyecto configurado.");
        }

        static PanelSettings EnsurePanelSettings()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            // El panel mide siempre al menos 400 × 720 unidades: en móviles altos sobra alto
            // y en pantallas anchas sobra ancho, pero el diseño nunca se recorta.
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(400, 720);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.clearColor = false;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static void EnsureSettingsAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<TrazoSettings>(SettingsPath) != null)
                return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<TrazoSettings>(), SettingsPath);
        }

        static void ConfigureAudioImport()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Resources/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                bool isMusic = Path.GetFileNameWithoutExtension(path) == "music_loop";

                var sample = importer.defaultSampleSettings;
                // La música se descomprime al vuelo; los efectos cortos quedan en memoria
                // para sonar sin retraso.
                sample.loadType = isMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                sample.compressionFormat = AudioCompressionFormat.Vorbis;
                sample.quality = isMusic ? 0.5f : 0.7f;
                importer.defaultSampleSettings = sample;
                importer.forceToMono = !isMusic;
                importer.loadInBackground = isMusic;
                importer.SaveAndReimport();
            }
        }

        static void BuildScene(PanelSettings panel)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Comparaciones explícitas con null: los objetos de Unity no admiten el operador ??.
            var cameraObject = GameObject.Find("Main Camera");
            if (cameraObject == null)
                cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            if (camera == null)
                camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            // Mismo color que el papel, para que nunca asome otro fondo.
            camera.backgroundColor = new Color32(0xFB, 0xF3, 0xE4, 0xFF);
            if (cameraObject.GetComponent<AudioListener>() == null)
                cameraObject.AddComponent<AudioListener>();

            var gameObject = GameObject.Find("Trazo");
            if (gameObject == null)
                gameObject = new GameObject("Trazo");
            var document = gameObject.GetComponent<UIDocument>();
            if (document == null)
                document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            if (gameObject.GetComponent<AudioManager>() == null)
                gameObject.AddComponent<AudioManager>();
            if (gameObject.GetComponent<TrazoGame>() == null)
                gameObject.AddComponent<TrazoGame>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "TRAZO";
            PlayerSettings.companyName = "Trazo";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TrazoBuild.Identifier);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0xFB, 0xF3, 0xE4, 0xFF);

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // Google Play exige ARM64, que en Unity requiere IL2CPP.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.renderOutsideSafeArea = true;
        }
    }
}
