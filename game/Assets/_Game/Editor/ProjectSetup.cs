using GD.App.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace GD.EditorTools
{
    /// <summary>Project settings by code (docs/decisions.md 2026-12-09, assets by code): node tools/unity.js run GD.EditorTools.ProjectSetup.Run
    /// Safe to run again; commit everything it changes.</summary>
    public static class ProjectSetup
    {
        public const string BootScene = "Assets/_Game/App/View/Boot.unity";
        public const string RenderAsset = "Assets/Settings/Mobile_RPAsset.asset";
        const string ShipModel = "Assets/_Game/Art/Models/Ships/nano.glb"; // the ship a new game flies (SaveData.Flying); a test keeps them equal
        const string PartsModel = "Assets/_Game/Art/Models/parts.glb";

        public static void Run()
        {
            Rendering();
            LookSetup.Run(RenderAsset); // no shadow maps; the volume profile the game camera grades with (Core/View/Resources/WorldLook.asset)
            Models();
            MaterialSetup.Run(); // the shader materials, before the models take them
            LookSetup.Materials(); // the models' materials finished from data/light.json (Art/Finishes, Core/View/Resources/WorldFinishes.asset): after the import, which they point into
            Player();
            Icons();
            Background();
            Boot();
            SolSetup.Run(); // Sol's model list (Features/Sol/View/Resources)
            MiningSetup.Run(); // Mining's and Combat's model lists (Features/*/View/Resources)
            CombatSetup.Run();
            FitSetup.Run(); // the module models the Fit screen renders (Features/Fit/View/Resources)
            ShipSetup.Run(); // a model for every ship class (App/View/Resources): the player's ship follows the class flown
            UiKitSetup.Run(); // the font asset and TextMesh Pro's settings (UI/Resources)
            DebugMenuSetup.Run(); // the model catalog and the viewer scene; adds the scene to the build list after Boot
            AssetDatabase.SaveAssets();
            Debug.Log("ProjectSetup: done");
        }

        /// <summary>One quality level, "Mobile", with the Mobile URP asset, for web and phones alike.</summary>
        static void Rendering()
        {
            var rp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(RenderAsset);
            GraphicsSettings.defaultRenderPipeline = rp;
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qs.FindProperty("m_QualitySettings");
            for (var i = levels.arraySize - 1; i >= 0; i--)
                if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue != "Mobile")
                    levels.DeleteArrayElementAtIndex(i);
            qs.FindProperty("m_CurrentQuality").intValue = 0;
            var perPlatform = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (var i = 0; i < perPlatform.arraySize; i++)
                perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 0;
            qs.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.renderPipeline = rp;
        }

        /// <summary>glTFast picks its shaders by the render pipeline at import time, so import again after setting URP.</summary>
        static void Models()
        {
            foreach (var guid in AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { "Assets/_Game/Art/Models" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        /// <summary>The game keeps running when the window or tab loses focus, in menus too (user, 2026-12-12). The game also sets <c>Application.runInBackground</c> when it starts. Run alone: node tools/unity.js run GD.EditorTools.ProjectSetup.Background.</summary>
        public static void Background()
        {
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        /// <summary>Name, IL2CPP on phones, no splash, our web template, no template leftovers. The bundle id waits for the user (board card store-release).</summary>
        static void Player()
        {
            PlayerSettings.productName = "Galaxy Drifters";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SplashScreen.show = false; // no "Made with Unity" (about 3 s); the page's own loader shows progress
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.WebGL.template = "PROJECT:GD"; // Assets/WebGLTemplates/GD: Unity wants templates in this folder
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; // gzip only (decisions 2026-12-09): Pages sends no
            PlayerSettings.WebGL.decompressionFallback = true;                    // Content-Encoding, so Unity's JavaScript unpacks it
            // Smaller and faster builds (task build-fast; effects in docs/operations.md). Stripping High on all three players; web only: IL2CPP
            // "OptimizeSize" (the native Android and iOS builds keep "OptimizeSpeed", runtime speed matters more there than the download; web on phones gets OptimizeSize).
            foreach (var target in new[] { NamedBuildTarget.WebGL, NamedBuildTarget.Android, NamedBuildTarget.iOS })
                PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            Landscape();
            EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
            EditorBuildSettings.RemoveConfigObject("com.unity.dt.app-ui");
        }

        /// <summary>The game icon (PNGs drawn by tools/icons.js): the default icon of every platform (iOS and Android's legacy and round icons scale it)
        /// and Android's adaptive layers. Run alone: node tools/unity.js run GD.EditorTools.ProjectSetup.Icons.</summary>
        public static void Icons()
        {
            const string dir = "Assets/_Game/Art/Icon/";
            Texture2D Load(string name)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(dir + name + ".png");
                if (imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled)
                {
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(dir + name + ".png");
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Load("icon") }, IconKind.Any);
            // Android's adaptive slots (kind 2), written through the settings asset: the Android module, which has the setters, is not on every machine.
            var bg = Load("icon_adaptive_bg");
            var fg = Load("icon_adaptive_fg");
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var targets = so.FindProperty("m_BuildTargetPlatformIcons");
            for (int i = 0; i < targets.arraySize; i++)
            {
                var target = targets.GetArrayElementAtIndex(i);
                if (target.FindPropertyRelative("m_BuildTarget").stringValue != "Android") continue;
                var icons = target.FindPropertyRelative("m_Icons");
                for (int j = 0; j < icons.arraySize; j++)
                {
                    var icon = icons.GetArrayElementAtIndex(j);
                    if (icon.FindPropertyRelative("m_Kind").intValue != 2) continue;
                    var tex = icon.FindPropertyRelative("m_Textures");
                    tex.arraySize = 2;
                    tex.GetArrayElementAtIndex(0).objectReferenceValue = bg;
                    tex.GetArrayElementAtIndex(1).objectReferenceValue = fg;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The Android and iOS builds turn with the phone but only between landscape left and right (docs/design/07-ui-controls.md). Unity keeps one
        /// orientation setting for the Player, which web and desktop ignore, so this changes nothing for them. Run alone: node tools/unity.js run GD.EditorTools.ProjectSetup.Landscape.</summary>
        public static void Landscape()
        {
            // Written through the settings asset itself: the PlayerSettings setters left ProjectSettings.asset unsaved in a batch run.
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            so.FindProperty("defaultScreenOrientation").intValue = (int)UIOrientation.AutoRotation;
            so.FindProperty("allowedAutorotateToPortrait").boolValue = false;
            so.FindProperty("allowedAutorotateToPortraitUpsideDown").boolValue = false;
            so.FindProperty("allowedAutorotateToLandscapeLeft").boolValue = true;
            so.FindProperty("allowedAutorotateToLandscapeRight").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Boot.unity holds only the GameRoot; everything else is spawned by code.</summary>
        static void Boot()
        {
            var (scene, root) = OneObjectScene<GameRoot>(BootScene, "GameRoot");
            var so = new SerializedObject(root);
            so.FindProperty("ship").objectReferenceValue = Load(ShipModel);
            so.FindProperty("parts").objectReferenceValue = Load(PartsModel);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, BootScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
        }

        /// <summary>A scene that holds one object with <typeparamref name="T"/>: the saved one when it exists (only its fields change, so Unity
        /// keeps its file ids and running a setup again rewrites nothing it did not mean to), else a new one.</summary>
        public static (Scene scene, T component) OneObjectScene<T>(string path, string name) where T : Component
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                var open = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var found = Object.FindAnyObjectByType<T>();
                if (found) return (open, found);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return (scene, new GameObject(name).AddComponent<T>());
        }

        static GameObject Load(string path) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new BuildFailedException($"{path} did not import as a model");
    }
}
