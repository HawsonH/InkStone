using System.Collections.Generic;
using System.Text.RegularExpressions;
using InkStone.Global.Contracts.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.Editor.Tests
{
public sealed class LocalizationCoverageTests
{
    private static readonly Regex ChineseCharacters = new(@"[\u3400-\u9fff]", RegexOptions.Compiled);

    [TearDown]
    public void TearDown() => LocalizationService.SetLanguage(GameLanguage.ChineseSimplified);

    [Test]
    public void EnabledScenes_AllAuthoredChineseUiTextHasEnglishTranslation()
    {
        var originalSetup = EditorSceneManager.GetSceneManagerSetup();
        var untranslated = new List<string>();
        LocalizationService.SetLanguage(GameLanguage.English);

        try
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled) continue;

                EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
                foreach (var text in Resources.FindObjectsOfTypeAll<Text>())
                {
                    if (!text.gameObject.scene.IsValid() || !ContainsChinese(text.text)) continue;
                    if (ContainsChinese(LocalizationService.Translate(text.text)))
                        untranslated.Add($"{scene.path} :: {GetHierarchyPath(text.transform)} :: {text.text}");
                }
            }
        }
        finally
        {
            RestoreSceneSetup(originalSetup);
        }

        Assert.That(untranslated, Is.Empty, "Authored UI text missing English translation:\n" + string.Join("\n", untranslated));
    }

    [Test]
    public void Bootstrap_GameFlowConfiguredChineseContentHasEnglishTranslation()
    {
        const string bootstrapScene = "Assets/Bootstrap/Scenes/Bootstrap.unity";
        var originalSetup = EditorSceneManager.GetSceneManagerSetup();
        var untranslated = new List<string>();
        LocalizationService.SetLanguage(GameLanguage.English);

        try
        {
            EditorSceneManager.OpenScene(bootstrapScene, OpenSceneMode.Single);
            foreach (var component in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (!component.gameObject.scene.IsValid() || component.GetType().Name != "GameFlowInstaller") continue;
                CollectUntranslatedStrings(component, untranslated);
            }
        }
        finally
        {
            RestoreSceneSetup(originalSetup);
        }

        Assert.That(untranslated, Is.Empty, "Configured GameFlow content missing English translation:\n" + string.Join("\n", untranslated));
    }

    private static void CollectUntranslatedStrings(Object target, ICollection<string> untranslated)
    {
        var serializedObject = new SerializedObject(target);
        var property = serializedObject.GetIterator();
        var enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (property.propertyType != SerializedPropertyType.String || !ContainsChinese(property.stringValue)) continue;
            if (ContainsChinese(LocalizationService.Translate(property.stringValue)))
                untranslated.Add($"{property.propertyPath} :: {property.stringValue}");
        }
    }

    private static bool ContainsChinese(string value) =>
        !string.IsNullOrEmpty(value) && ChineseCharacters.IsMatch(value);

    private static void RestoreSceneSetup(SceneSetup[] originalSetup)
    {
        if (originalSetup.Length > 0)
        {
            EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static string GetHierarchyPath(Transform transform)
    {
        var path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }

        return path;
    }
}
}
