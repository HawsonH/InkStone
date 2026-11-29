using System.Text.RegularExpressions;
using InkStone.Global.Contracts.Localization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.Editor.Tests
{
public sealed class LocalizationServiceTests
{
    [TestCase("普通石", "Common Stone")]
    [TestCase("良质石", "Fine Stone")]
    [TestCase("上质石", "Superior Stone")]
    [TestCase("珍稀石", "Rare Stone")]
    [TestCase("极品石", "Supreme Stone")]
    public void StoneGrade_UsesCurrentLanguage(string chinese, string english)
    {
        LocalizationService.SetLanguage(GameLanguage.ChineseSimplified);
        Assert.That(LocalizationService.Translate(chinese), Is.EqualTo(chinese));
        LocalizationService.SetLanguage(GameLanguage.English);
        Assert.That(LocalizationService.Translate(chinese), Is.EqualTo(english));
    }

    [TearDown]
    public void TearDown() => LocalizationService.SetLanguage(GameLanguage.ChineseSimplified);

    [Test]
    public void English_TranslatesSelectedQuarryDescriptionAndStats()
    {
        LocalizationService.SetLanguage(GameLanguage.English);

        var description = LocalizationService.Format("{0}\n石材：{1} · 体力消耗：{2}",
            "已开放的端石采集地点。", "端石", 1);

        Assert.That(description, Is.EqualTo("Open for Duan stone quarrying.\nStone: Duan Stone · Stamina cost: 1"));
    }

    [Test]
    public void English_TranslatesExactAndDynamicUiText()
    {
        LocalizationService.SetLanguage(GameLanguage.English);

        Assert.That(LocalizationService.Translate("仓库"), Is.EqualTo("Warehouse"));
        Assert.That(LocalizationService.Translate("第 2 / 3 层"), Is.EqualTo("Layer 2 / 3"));
        Assert.That(LocalizationService.Translate("第 2 / 3 层  ·  当前层 45%"),
            Is.EqualTo("Layer 2 / 3 · Current layer 45%"));
        Assert.That(LocalizationService.Translate("总进度 48%"), Is.EqualTo("Overall progress 48%"));
        Assert.That(LocalizationService.Translate("奖励 700 铜钱"), Is.EqualTo("Reward 700 coins"));
        Assert.That(LocalizationService.Translate("仓库可交付 2 件"), Is.EqualTo("2 eligible in warehouse"));
    }

    [TestCase("当前石头：端溪原石", "Current stone: Duanxi Raw Stone")]
    [TestCase("第 2 / 5 张", "Design 2 / 5")]
    [TestCase("当前矿坑：端溪采石场", "Current mine: Duanxi Quarry")]
    [TestCase("本次开采 +15%", "Quarry progress +15%")]
    [TestCase("品级：普通石 | 最低评分：不限", "Grade: Common Stone | Minimum score: Any")]
    [TestCase("设计：松鹤", "Design: Pine and Crane")]
    [TestCase("工序：Polishing", "Stage: Polishing")]
    [TestCase("已选择：莲华 · 普通 · 80/100", "Selected: Lotus · Common · 80/100")]
    [TestCase("体力 10/20", "Stamina 10/20")]
    [TestCase("出售 莲华\n普通 · 获得 300 铜钱", "Sell Lotus\nCommon · Receive 300 coins")]
    public void English_TranslatesRuntimeCompositionsWithoutChinese(string source, string expected)
    {
        LocalizationService.SetLanguage(GameLanguage.English);

        var translated = LocalizationService.Translate(source);

        Assert.That(translated, Is.EqualTo(expected));
        Assert.That(Regex.IsMatch(translated, @"[\u3400-\u9fff]"), Is.False);
    }

    [Test]
    public void Chinese_PreservesAuthoredText()
    {
        LocalizationService.SetLanguage(GameLanguage.ChineseSimplified);

        Assert.That(LocalizationService.Translate("订单"), Is.EqualTo("订单"));
    }

    [Test]
    public void Chinese_NormalizesAccidentallySerializedEnglishKeys()
    {
        LocalizationService.SetLanguage(GameLanguage.ChineseSimplified);

        Assert.That(LocalizationService.Translate("Return"), Is.EqualTo("返回"));
        Assert.That(LocalizationService.Translate("English"), Is.EqualTo("英文"));
    }

    [Test]
    public void DynamicBinding_RepeatedLanguageChangesPreserveArguments()
    {
        var owner = new GameObject("LocalizedProgress", typeof(RectTransform), typeof(Text));
        try
        {
            var text = owner.GetComponent<Text>();
            LocalizedText.Set(text, "第 {0} / {1} 层  ·  当前层 {2}%", 2, 4, 37);
            for (var iteration = 0; iteration < 10; iteration++)
            {
                LanguageState.Set(GameLanguage.English);
                Assert.That(text.text, Is.EqualTo("Layer 2 / 4 · Current layer 37%"));
                LanguageState.Set(GameLanguage.ChineseSimplified);
                Assert.That(text.text, Is.EqualTo("第 2 / 4 层  ·  当前层 37%"));
            }
            LanguageState.Set(GameLanguage.English);
            LocalizedText.Set(text, "总进度 {0}%", 63);
            Assert.That(text.text, Is.EqualTo("Overall progress 63%"));
        }
        finally { Object.DestroyImmediate(owner); }
    }
}
}
