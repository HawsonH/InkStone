using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.Global.Contracts.Feedback;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Feedback.Editor
{
    public static class FeedbackAssetInstaller
    {
        public const string ProfilePath = "Assets/Feedback/Config/GameFeedback.asset";
        public const string MixerPath = "Assets/Feedback/Config/GameFeedback.mixer";
        private const string BootstrapPath = "Assets/Bootstrap/Scenes/Bootstrap.unity";

        [MenuItem("InkStone/Feedback/Install or Repair Feedback")]
        public static void Install()
        {
            Directory.CreateDirectory("Assets/Feedback/Config");
            AssetDatabase.Refresh();
            ConfigureAudio();
            var mixer = MixerAssetAuthoring.Ensure(MixerPath);
            var profile = EnsureProfile();
            foreach (var entry in EditorBuildSettings.scenes.Where(item => item.enabled))
            {
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                RepairScene(scene, entry.path == BootstrapPath, profile, mixer);
                foreach (var root in scene.GetRootGameObjects())
                foreach (var audio in root.GetComponentsInChildren<AudioSource>(true))
                    if (entry.path.Contains("PolishingWaxing")) Object.DestroyImmediate(audio);
                EditorSceneManager.SaveScene(scene);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/SceneModules", "Assets/GameSystems/GameFlow/Unity/Resources" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (RepairPrefab(root)) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            InkStone.SceneModules.Settings.Editor.SettingsSceneAssetBuilder.Build();
            EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Validate();
            Debug.Log("Feedback installation and validation completed.");
        }

        // This narrow operation never opens, saves or imports another asset.
        public static void RepairScene(Scene scene, bool bootstrap, FeedbackProfile profile, AudioMixer mixer)
        {
            if (!scene.IsValid() || !scene.isLoaded) throw new ArgumentException("A loaded scene is required.");
            if (bootstrap)
            {
                if (profile == null || mixer == null) throw new InvalidOperationException("Explicit feedback assets are required.");
                var owner = scene.GetRootGameObjects().Single(item => item.GetComponents<MonoBehaviour>()
                    .Any(component => component != null && component.GetType().Name == "Bootstrapper"));
                var controller = owner.GetComponent<GameFeedbackController>() ?? owner.AddComponent<GameFeedbackController>();
                var serialized = new SerializedObject(controller);
                serialized.FindProperty("profile").objectReferenceValue = profile;
                serialized.FindProperty("mixer").objectReferenceValue = mixer;
                serialized.FindProperty("musicOutput").objectReferenceValue = mixer.FindMatchingGroups("Music").Single();
                serialized.FindProperty("effectsOutput").objectReferenceValue = mixer.FindMatchingGroups("Effects").Single();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (owner.GetComponent<AudioListener>() == null) owner.AddComponent<AudioListener>();
            }
            else
            {
                foreach (var root in scene.GetRootGameObjects())
                foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(listener);
            }
            foreach (var root in scene.GetRootGameObjects()) RepairPrefab(root);
        }

        public static bool RepairPrefab(GameObject root)
        {
            var changed = false;
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<FeedbackButtonSound>() != null) continue;
                button.gameObject.AddComponent<FeedbackButtonSound>();
                changed = true;
            }
            return changed;
        }

        private static FeedbackProfile EnsureProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<FeedbackProfile>(ProfilePath);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<FeedbackProfile>();
            profile.Music = Clip("Music/asianoriental1.ogg");
            profile.Cues.Add(Cue(FeedbackCue.Button, "click_001", .24f, .06f, 0, -1));
            profile.Cues.Add(Cue(FeedbackCue.Selection, "switch_001", .25f, .10f, 1, 4));
            profile.Cues.Add(Cue(FeedbackCue.MiningHit, "impactMining_000", .75f, .08f, 2, 6));
            profile.Cues.Add(Cue(FeedbackCue.MiningHeavyHit, "impactMining_002", .9f, .08f, 3, 0));
            profile.Cues.Add(Cue(FeedbackCue.MiningBreak, "impactMining_004", .95f, .4f, 5, 16));
            profile.Cues.Add(Cue(FeedbackCue.CarvingContact, "scrape-1", .45f, .08f, 1, 4));
            profile.Cues.Add(Cue(FeedbackCue.PolishingContact, "scrape-3", .40f, .12f, 1, 4));
            profile.Cues.Add(Cue(FeedbackCue.WaxingContact, "cloth1", .45f, .18f, 1, 4));
            profile.Cues.Add(Cue(FeedbackCue.StrokeComplete, "confirmation_001", .22f, .12f, 3, 4));
            profile.Cues.Add(Cue(FeedbackCue.LayerComplete, "confirmation_001", .35f, .18f, 4, 16));
            profile.Cues.Add(Cue(FeedbackCue.StageComplete, "confirmation_001", .55f, .4f, 5, 16));
            AssetDatabase.CreateAsset(profile, ProfilePath);
            return profile;
        }

        private static FeedbackCueSettings Cue(FeedbackCue cue, string file, float gain, float interval, int priority, int preset) =>
            new FeedbackCueSettings { Cue = cue, Clip = Clip("Effects/" + file + ".ogg"), Gain = gain, MinimumInterval = interval, HapticPriority = priority, AndroidPreset = preset };

        private static AudioClip Clip(string relativePath) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Feedback/Audio/" + relativePath)
            ?? throw new InvalidOperationException("Missing feedback clip: " + relativePath);

        private static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Feedback/Audio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var music = path.Contains("/Music/");
                var settings = importer.defaultSampleSettings;
                settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .8f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = !music;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("InkStone/Feedback/Validate Feedback")]
        public static void Validate()
        {
            var profile = AssetDatabase.LoadAssetAtPath<FeedbackProfile>(ProfilePath) ?? throw new InvalidOperationException("Missing feedback profile.");
            if (profile.Music == null) throw new InvalidOperationException("Missing feedback music.");
            foreach (FeedbackCue cue in Enum.GetValues(typeof(FeedbackCue)))
                if (profile.Cues.Count(item => item.Cue == cue && item.Clip != null) != 1)
                    throw new InvalidOperationException("Missing or duplicate feedback cue: " + cue);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null || !mixer.GetFloat("MusicVolume", out _) || !mixer.GetFloat("EffectsVolume", out _))
                throw new InvalidOperationException("Missing exposed feedback mixer volumes.");
            var scene = EditorSceneManager.OpenPreviewScene(BootstrapPath);
            try { ValidateBootstrap(scene, profile, mixer); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        public static void ValidateBootstrap(Scene scene, FeedbackProfile profile, AudioMixer mixer)
        {
            var roots = scene.GetRootGameObjects();
            var controllers = roots.SelectMany(root => root.GetComponentsInChildren<GameFeedbackController>(true)).ToArray();
            var listeners = roots.SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)).ToArray();
            if (controllers.Length != 1 || listeners.Length != 1 || listeners[0].gameObject != controllers[0].gameObject)
                throw new InvalidOperationException("Bootstrap requires one feedback owner and one colocated AudioListener.");
            var serialized = new SerializedObject(controllers[0]);
            if (serialized.FindProperty("profile").objectReferenceValue != profile ||
                serialized.FindProperty("mixer").objectReferenceValue != mixer ||
                serialized.FindProperty("musicOutput").objectReferenceValue != mixer.FindMatchingGroups("Music").Single() ||
                serialized.FindProperty("effectsOutput").objectReferenceValue != mixer.FindMatchingGroups("Effects").Single())
                throw new InvalidOperationException("Bootstrap feedback profile or mixer groups are not explicitly bound.");
        }
    }
}
