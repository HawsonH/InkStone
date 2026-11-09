using System;
using UnityEngine;
using NUnit.Framework;

namespace InkStone.GameContent.Art.Tests
{

public sealed class ArtSpriteCatalogTests
{
    private Texture2D _texture;
    private Sprite _exact;
    private Sprite _fallback;
    private ArtSpriteCatalog _catalog;

    [SetUp]
    public void SetUp()
    {
        _texture = new Texture2D(2, 2);
        _exact = Sprite.Create(_texture, new Rect(0, 0, 1, 1), Vector2.zero);
        _fallback = Sprite.Create(_texture, new Rect(1, 0, 1, 1), Vector2.zero);
        _catalog = ScriptableObject.CreateInstance<ArtSpriteCatalog>();
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(_exact);
        UnityEngine.Object.DestroyImmediate(_fallback);
        UnityEngine.Object.DestroyImmediate(_texture);
        UnityEngine.Object.DestroyImmediate(_catalog);
    }

    [Test]
    public void Resolve_UsesExactRawStoneMappingBeforeFallback()
    {
        var key = ArtAssetKey.RawStone("raw-stone.duan.rectangle.001");
        _catalog.ReplaceContent(
            new[] { new ArtSpriteEntry(key, _exact) },
            new[] { new ArtSpriteFallback(ArtFallbackKind.RawStone, _fallback) });

        Assert.That(_catalog.TryResolve(key, out var sprite), Is.True);
        Assert.That(sprite, Is.SameAs(_exact));
    }

    [Test]
    public void Resolve_WhenExactIsMissing_UsesTypedFallback()
    {
        _catalog.ReplaceContent(
            Array.Empty<ArtSpriteEntry>(),
            new[] { new ArtSpriteFallback(ArtFallbackKind.Finished, _fallback) });

        Assert.That(
            _catalog.TryResolve(
                ArtAssetKey.Finished("raw-1", "design-1", FinishedSpriteRole.Thumbnail),
                out var sprite),
            Is.True);
        Assert.That(sprite, Is.SameAs(_fallback));
    }

    [Test]
    public void ProcessFrame_UsesRawStoneAndDesignAsCompositeIdentity()
    {
        var first = ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Carving, 1);
        var second = ArtAssetKey.ProcessFrame("raw-2", "design.cloud", ProcessVisualStage.Carving, 1);

        Assert.That(first, Is.Not.EqualTo(second));
        Assert.That(first.Value, Is.EqualTo("stone/inkstone/raw-1/design.cloud/process/carving/001"));
    }

    [Test]
    public void GetProcessFrames_ReturnsContiguousFramesInNumericOrder()
    {
        var second = Sprite.Create(_texture, new Rect(0, 1, 1, 1), Vector2.zero);
        try
        {
            _catalog.ReplaceContent(
                new[]
                {
                    new ArtSpriteEntry(
                        ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Carving, 2),
                        second),
                    new ArtSpriteEntry(
                        ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Carving, 1),
                        _exact)
                },
                Array.Empty<ArtSpriteFallback>());

            var frames = _catalog.GetProcessFrames("raw-1", "design.cloud", ProcessVisualStage.Carving);

            Assert.That(frames, Is.EqualTo(new[] { _exact, second }));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void TryGetProcessFramesExact_RejectsAGapInsteadOfSilentlyTruncating()
    {
        _catalog.ReplaceContent(
            new[]
            {
                new ArtSpriteEntry(
                    ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Polishing, 1),
                    _exact),
                new ArtSpriteEntry(
                    ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Polishing, 3),
                    _fallback)
            },
            Array.Empty<ArtSpriteFallback>());

        Assert.That(_catalog.TryGetProcessFramesExact(
            "raw-1", "design.cloud", ProcessVisualStage.Polishing, out var frames, out var error), Is.False);
        Assert.That(frames, Is.Empty);
        Assert.That(error, Does.Contain("002"));
    }

    [Test]
    public void TryGetProcessFramesExact_RejectsRegisteredNullFrame()
    {
        _catalog.ReplaceContent(
            new[]
            {
                new ArtSpriteEntry(
                    ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Waxing, 1),
                    _exact),
                new ArtSpriteEntry(
                    ArtAssetKey.ProcessFrame("raw-1", "design.cloud", ProcessVisualStage.Waxing, 2),
                    null)
            },
            Array.Empty<ArtSpriteFallback>());

        Assert.That(_catalog.TryGetProcessFramesExact(
            "raw-1", "design.cloud", ProcessVisualStage.Waxing, out var frames, out var error), Is.False);
        Assert.That(frames, Is.Empty);
        Assert.That(error, Does.Contain("映射为空"));
    }

    [TestCase("../card")]
    [TestCase("card/../frame")]
    [TestCase("card/..")]
    [TestCase("card/./frame")]
    public void Ui_RejectsRelativeTraversalSegments(string value)
    {
        Assert.That(
            () => ArtAssetKey.Ui(value),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void ValidateCatalog_ReportsDuplicateKeys()
    {
        var key = ArtAssetKey.Ui("card/frame");
        _catalog.ReplaceContent(
            new[]
            {
                new ArtSpriteEntry(key, _exact),
                new ArtSpriteEntry(key, _fallback)
            },
            Array.Empty<ArtSpriteFallback>());

        Assert.That(
            _catalog.ValidateCatalog(),
            Has.Some.Matches<ArtCatalogIssue>(issue =>
                issue.Severity == ArtCatalogIssueSeverity.Error &&
                issue.Message.Contains("重复")));
    }
}
}
