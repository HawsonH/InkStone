using System;
using System.IO;
using System.Linq;
using InkStone.SceneModules.CraftPresentation;
using InkStone.GameContent.Art;
using UnityEditor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.SceneModules.Carving.Tests
{

public sealed class CarvingArchitectureTests
{
    [Test]
    public void AuthoredScene_HasNoProgressBarOrPercentage()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/SceneModules/Carving/Scenes/Carving.unity", OpenSceneMode.Single);
            var objects = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (var name in new[] { "ProgressOuterFrame", "ProgressBack", "ProgressFill", "ProgressText", "BarFrame", "BarFill" })
                Assert.That(objects.Any(go => go.name == name), Is.False, name);
            var bench = objects.Select(go => go.GetComponent<HandmakeWorkbench>()).First(value => value != null);
            var serialized = new SerializedObject(bench);
            Assert.That(serialized.FindProperty("progressFill").objectReferenceValue, Is.Null);
            Assert.That(serialized.FindProperty("progressText").objectReferenceValue, Is.Null);
            Assert.DoesNotThrow(() => bench.SetProgress(.5f));
        }
        finally
        {
            if (setup.Any(entry => entry.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    [Test]
    public void RuntimeAssembly_DoesNotReferenceDesignOrQuarry()
    {
        var references = typeof(CarvingScoreRules).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Design")), Is.False);
        Assert.That(references.Any(reference => reference.Name.StartsWith("InkStone.Quarry")), Is.False);
    }

    [Test]
    public void ProductionSource_DoesNotDirectlyLoadOrUnloadScenes()
    {
        var moduleDirectory = Path.Combine(Application.dataPath, "SceneModules", "Carving");
        var sourceFiles = Directory.GetFiles(moduleDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsUnderTestsDirectory(path));

        foreach (var sourceFile in sourceFiles)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.That(source, Does.Not.Contain("SceneManager.LoadScene"), $"Forbidden scene loading API in {sourceFile}.");
            Assert.That(source, Does.Not.Contain("UnloadSceneAsync"), $"Forbidden scene unloading API in {sourceFile}.");
        }
    }

    [Test]
    public void CarvingPath_RejectsWrongIdentityAndOutOfRangeCoordinates()
    {
        var path = ScriptableObject.CreateInstance<CarvingPathAsset>();
        try
        {
            path.ConfigureIdentity("raw-1", "design-1", 1);
            path.ReplaceImportedContent(3, new[]
            {
                new CarvingStroke
                {
                    id = "invalid",
                    points = new[] { new Vector2(.2f, .2f), new Vector2(1.2f, .5f) }
                }
            });

            Assert.That(path.TryValidate("raw-1", "design-1", 1, true, out var error), Is.False);
            Assert.That(error, Does.Contain("0-1"));
            Assert.That(path.TryValidate("raw-2", "design-1", 1, true, out error), Is.False);
            Assert.That(error, Does.Contain("归属不匹配"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(path);
        }
    }

    [Test]
    public void EveryAuthoredDesign_HasDraftAndExactlyOnePathPerNumberedFrame()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>("Assets/GameContent/Config/ArtSpriteCatalog.asset");
        var library = CarvingPathLibrary.Load();
        Assert.That(catalog, Is.Not.Null);
        Assert.That(library, Is.Not.Null);
        var groups = library.Entries.GroupBy(entry => (entry.rawStoneContentId, entry.designId)).ToArray();
        Assert.That(groups, Has.Length.EqualTo(10));
        foreach (var group in groups)
        {
            Assert.That(AuthoredProcessArt.TryValidateDesignPackage(catalog, library, group.Key.rawStoneContentId,
                group.Key.designId, out var error), Is.True, error);
            Assert.That(catalog.TryGetProcessFramesExact(group.Key.rawStoneContentId, group.Key.designId,
                ProcessVisualStage.Carving, out var frames, out error), Is.True, error);
            Assert.That(group.Select(entry => entry.transitionSequence).OrderBy(sequence => sequence),
                Is.EqualTo(Enumerable.Range(0, frames.Count)), group.Key.designId);
            Assert.That(library.TryGetExact(group.Key.rawStoneContentId, group.Key.designId, 0, out var initial, out error), Is.True, error);
            Assert.That(initial.TransitionSequence, Is.Zero);
        }
    }

    [Test]
    public void CarvingScene_CameraRendersTheWorldLayerUsedByItsBackgroundAndStone()
    {
        const string scenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var camera = FindInScene<Camera>(scene, "SceneModuleCamera");
            var background = FindInScene<SpriteRenderer>(scene, "Background");
            var root = FindInScene<CarvingSceneRoot>(scene, "DiaokeController");

            Assert.That(camera, Is.Not.Null);
            Assert.That(background, Is.Not.Null);
            Assert.That(root, Is.Not.Null);
            Assert.That(camera.cullingMask & (1 << background.gameObject.layer), Is.Not.EqualTo(0),
                "The carving camera must render the world-space background layer.");
            Assert.That(camera.cullingMask & (1 << root.gameObject.layer), Is.Not.EqualTo(0),
                "The carving camera must render the stone and guide layer.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void CarvingScene_UsesTheFullDeviceViewportAndAnEnabledAuthoredBackground()
    {
        const string scenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var camera = FindInScene<Camera>(scene, "SceneModuleCamera");
            var background = FindInScene<SpriteRenderer>(scene, "Background");

            Assert.That(camera, Is.Not.Null);
            Assert.That(background, Is.Not.Null);
            Assert.That(camera.GetComponent<PortraitFixedDisplay>(), Is.Null,
                "Carving owns a cover background and must not add fixed-aspect black bars.");
            Assert.That(camera.rect.x, Is.EqualTo(0f));
            Assert.That(camera.rect.y, Is.EqualTo(0f));
            Assert.That(camera.rect.width, Is.EqualTo(1f));
            Assert.That(camera.rect.height, Is.EqualTo(1f));
            Assert.That(background.enabled, Is.True,
                "The authored room background must render behind the workbench from the first frame.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void WorkbenchPointer_UsesTheGeneratedChiselInsteadOfTheLegacyResourcesFallback()
    {
        const string prefabPath = "Assets/SceneModules/Carving/Prefabs/HandmakeWorkbench.prefab";
        const string chiselPath = "Assets/SceneModules/CraftPresentation/Art/Tools/carving_chisel.png";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var pointer = prefab.GetComponentInChildren<WorkbenchToolPointer>(true);
        var serialized = new SerializedObject(pointer);

        Assert.That(prefab, Is.Not.Null);
        Assert.That(pointer, Is.Not.Null);
        Assert.That(AssetDatabase.GetAssetPath(serialized.FindProperty("carvingTool").objectReferenceValue), Is.EqualTo(chiselPath));
        Assert.That(serialized.FindProperty("polishingTool").objectReferenceValue, Is.Not.Null);
        Assert.That(serialized.FindProperty("waxingTool").objectReferenceValue, Is.Not.Null);
    }

    private static T FindInScene<T>(Scene scene, string objectName) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var component in root.GetComponentsInChildren<T>(true))
            {
                if (component.name == objectName)
                    return component;
            }
        }

        return null;
    }

    private static bool IsUnderTestsDirectory(string path)
    {
        var testsSegment = $"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}";
        return path.IndexOf(testsSegment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
}
