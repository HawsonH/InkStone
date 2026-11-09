using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settings.Tests
{
public sealed class SettingsAuthoredSceneTests
{
    private const string ScenePath = "Assets/SceneModules/Settings/Scenes/Settings.unity";

    [Test]
    public void Scene_UsesV04PanelWithOnlyImplementedSettingsControls()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var safeArea = Find(scene, "SafeArea").GetComponent<RectTransform>();
        var panel = Find(scene, "SettingsPanel").GetComponent<Image>();
        var panelRect = panel.rectTransform;
        var toggles = Find(scene, "LanguageToggleGroup").GetComponent<ToggleGroup>();
        var buttons = scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Button>(true))
            .ToArray();

        Assert.That(safeArea, Is.Not.Null);
        Assert.That(panelRect.anchorMin, Is.EqualTo(new Vector2(.5f, .5f)));
        Assert.That(panelRect.anchorMax, Is.EqualTo(new Vector2(.5f, .5f)));
        Assert.That(Mathf.Abs(panelRect.anchoredPosition.x), Is.LessThan(.01f));
        Assert.That(panelRect.rect.width, Is.LessThanOrEqualTo(1080f));
        Assert.That(panel.preserveAspect, Is.True);
        Assert.That(panel.sprite.name, Is.EqualTo("settings_main_panel"));
        Assert.That(toggles.allowSwitchOff, Is.False);
        Assert.That(buttons, Has.Length.EqualTo(2));
        Assert.That(buttons.All(button => button.GetComponent<RectTransform>().rect.height >= 88f), Is.True);
        AssertButtonLabel(Find(scene, "BackButton"), "返回");
        AssertButtonLabel(Find(scene, "SaveButton"), "保存");

        Assert.That(Find(scene, "Dimmer").GetComponent<Image>().color.a, Is.EqualTo(.45f).Within(.001f));
        Assert.That(Find(scene, "AudioGroup").GetComponent<Image>(), Is.Null);
        Assert.That(Find(scene, "LanguageGroup").GetComponent<Image>(), Is.Null);
        Assert.That(FindOptional(scene, "OtherGroup"), Is.Null);
        Assert.That(FindOptional(scene, "HelpButton"), Is.Null);
        Assert.That(FindOptional(scene, "AboutButton"), Is.Null);
        Assert.That(FindOptional(scene, "ExitButton"), Is.Null);
        Assert.That(Find(scene, "MusicIcon").GetComponent<Image>().sprite.name, Is.EqualTo("music_icon"));
        Assert.That(Find(scene, "MusicSliderFrame").GetComponent<Image>().sprite.name, Is.EqualTo("music_value_bar"));
        Assert.That(Find(scene, "SoundEffectsIcon").GetComponent<Image>().sprite.name, Is.EqualTo("effects_icon"));
        Assert.That(Find(scene, "SoundEffectsSliderFrame").GetComponent<Image>().sprite.name, Is.EqualTo("effects_value_bar"));

        AssertInsidePanel(panelRect, Find(scene, "AudioGroup").GetComponent<RectTransform>());
        AssertInsidePanel(panelRect, Find(scene, "LanguageGroup").GetComponent<RectTransform>());
        AssertInsidePanel(safeArea, Find(scene, "BackButton").GetComponent<RectTransform>());
        AssertInsidePanel(safeArea, Find(scene, "SaveButton").GetComponent<RectTransform>());
    }

    private static void AssertInsidePanel(RectTransform panel, RectTransform child)
    {
        Canvas.ForceUpdateCanvases();
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(panel, child);
        Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(panel.rect.xMin - .01f));
        Assert.That(bounds.max.x, Is.LessThanOrEqualTo(panel.rect.xMax + .01f));
        Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(panel.rect.yMin - .01f));
        Assert.That(bounds.max.y, Is.LessThanOrEqualTo(panel.rect.yMax + .01f));
    }

    private static void AssertButtonLabel(GameObject owner, string expected)
    {
        var label = owner.GetComponentsInChildren<Text>(true).Single(item => item.name == "Label");
        Assert.That(label.text, Is.EqualTo(expected));
        Assert.That(label.raycastTarget, Is.False);
        Assert.That(label.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
    }

    private static GameObject Find(UnityEngine.SceneManagement.Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == name)
            .gameObject;

    private static GameObject FindOptional(UnityEngine.SceneManagement.Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(item => item.name == name)
            ?.gameObject;
}
}
