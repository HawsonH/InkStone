using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.GameContent.Art.Editor;
using InkStone.SceneModules.Carving;
using InkStone.SceneModules.CraftPresentation;
using InkStone.SceneModules.Design;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InkStoneProcessArtPreparation
{
    private const string StonesRoot = "Assets/GameContent/Art/Stones/Shapes";
    private const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";
    private const string DesignScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";
    private const string CarvingScenePath = "Assets/SceneModules/Carving/Scenes/Carving.unity";

    private static readonly string[] ProcessStages = { "Carving", "Polishing", "Waxing" };

    [MenuItem("Tools/InkStone/Art/Validate Process Art And Scene References")]
    public static void PrepareForBuild()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureContentImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var authoredDesigns = DiscoverAuthoredDesigns();
        ValidateAuthoredContent(authoredDesigns);
        var snapshot = ArtSpriteCatalogBuilder.ScanProject();
        if (snapshot.Errors.Count > 0)
            throw new InvalidOperationException("美术目录校验失败：\n- " + string.Join("\n- ", snapshot.Errors));

        var temporaryCatalog = ScriptableObject.CreateInstance<ArtSpriteCatalog>();
        try
        {
            temporaryCatalog.ReplaceContent(snapshot.Entries, snapshot.Fallbacks);
            var library = CarvingPathLibrary.Load();
            if (library == null)
                throw new InvalidOperationException("缺少 CarvingPathLibrary 资源。");

            SynchronizeCarvingPathLibrary(temporaryCatalog, library, authoredDesigns);
            foreach (var authoredDesign in authoredDesigns)
            {
                if (!AuthoredProcessArt.TryValidateDesignPackage(
                        temporaryCatalog,
                        library,
                        authoredDesign.RawStoneContentId,
                        authoredDesign.DesignId,
                        out var error))
                    throw new InvalidOperationException(error);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temporaryCatalog);
        }

        ArtSpriteCatalogBuilder.RebuildCatalog();
        RepairSceneReference<DesignSceneRoot>(DesignScenePath);
        RepairSceneReference<CarvingSceneRoot>(CarvingScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("InkStone authored process art and scene references are valid.");
    }

    public static void PrepareFromCommandLine() => PrepareForBuild();

    private static void ConfigureContentImporters()
    {
        foreach (var path in Directory.GetFiles(StonesRoot, "*.png", SearchOption.AllDirectories)
                     .Select(NormalizePath))
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException($"Texture was not imported: {path}");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.isReadable = path.Contains("/Process/", StringComparison.OrdinalIgnoreCase);
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 4096,
                format = TextureImporterFormat.RGBA32,
                textureCompression = TextureImporterCompression.Uncompressed,
                compressionQuality = 100
            });
            importer.SaveAndReimport();
        }
    }

    private static IReadOnlyList<AuthoredDesign> DiscoverAuthoredDesigns()
    {
        var designs = new List<AuthoredDesign>();
        foreach (var inkstonesDirectory in Directory.GetDirectories(StonesRoot, "Inkstones", SearchOption.AllDirectories))
        {
            var rawDirectory = Directory.GetParent(inkstonesDirectory);
            if (rawDirectory == null) continue;
            foreach (var designDirectory in Directory.GetDirectories(inkstonesDirectory, "design.*", SearchOption.TopDirectoryOnly))
                designs.Add(new AuthoredDesign(
                    rawDirectory.Name,
                    Path.GetFileName(designDirectory),
                    NormalizePath(designDirectory)));
        }
        if (designs.Count == 0)
            throw new InvalidOperationException("未找到原石与设计目录：" + StonesRoot);
        var duplicate = designs.GroupBy(item => item.RawStoneContentId + "|" + item.DesignId, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate != null)
            throw new InvalidOperationException("重复的原石与设计目录：" + duplicate.Key);
        return designs
            .OrderBy(item => item.RawStoneContentId, StringComparer.Ordinal)
            .ThenBy(item => item.DesignId, StringComparer.Ordinal)
            .ToArray();
    }

    private static void ValidateAuthoredContent(IReadOnlyList<AuthoredDesign> authoredDesigns)
    {
        var errors = new List<string>();
        foreach (var authoredDesign in authoredDesigns)
        {
            var rawImagePath = TryGetRawStoneImagePath(authoredDesign);
            if (rawImagePath == null)
            {
                errors.Add($"{authoredDesign}: 无法解析原石目录。");
                continue;
            }
            ValidateRequiredSprite(
                rawImagePath,
                false,
                errors);
            ValidateRequiredSprite(authoredDesign.RootPath + "/Draft/Main.png", false, errors);
            ValidateRequiredSprite(authoredDesign.RootPath + "/Draft/Thumbnail.png", false, errors);
            ValidateRequiredSprite(authoredDesign.RootPath + "/Finished/Main.png", false, errors);
            ValidateRequiredSprite(authoredDesign.RootPath + "/Finished/Thumbnail.png", false, errors);

            foreach (var stage in ProcessStages)
                ValidateSequence(authoredDesign, stage, authoredDesign.RootPath + "/Process/" + stage, errors);
        }

        if (errors.Count > 0)
            throw new InvalidOperationException("Authored process art validation failed:\n- " +
                                                string.Join("\n- ", errors));
    }

    private static void SynchronizeCarvingPathLibrary(
        IArtSpriteCatalog catalog,
        CarvingPathLibrary library,
        IReadOnlyList<AuthoredDesign> authoredDesigns)
    {
        var expected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var authoredDesign in authoredDesigns)
        {
            if (!AuthoredProcessArt.TryGetSequence(
                    catalog,
                    authoredDesign.RawStoneContentId,
                    authoredDesign.DesignId,
                    ProcessVisualStage.Carving,
                    out var frames,
                    out var error))
                throw new InvalidOperationException(error);
            for (var transition = 0; transition < frames.Count; transition++)
                expected.Add(PathKey(authoredDesign.RawStoneContentId, authoredDesign.DesignId, transition));
        }

        var entries = library.Entries.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var key = PathKey(entry.rawStoneContentId, entry.designId, entry.transitionSequence);
            if (!seen.Add(key))
                throw new InvalidOperationException("走线资源重复登记：" + key);
            if (!expected.Contains(key))
                throw new InvalidOperationException("走线没有匹配的雕刻转换：" + key);
            if (entry.transitionPath == null)
                throw new InvalidOperationException("走线无效：" + key + "：路径引用为空。");
            if (!entry.transitionPath.TryValidate(
                    entry.rawStoneContentId,
                    entry.designId,
                    entry.transitionSequence,
                    false,
                    out var error))
                throw new InvalidOperationException("走线无效：" + key + "：" + error);
        }
        foreach (var key in expected)
            if (!seen.Contains(key))
                throw new InvalidOperationException("缺少雕刻走线：" + key);

        var changed = false;
        for (var index = 0; index < entries.Length; index++)
        {
            var entry = entries[index];
            catalog.TryGetProcessFramesExact(
                entry.rawStoneContentId,
                entry.designId,
                ProcessVisualStage.Carving,
                out var frames,
                out _);
            Sprite source;
            if (entry.transitionSequence == 0)
                catalog.TryGetExact(ArtAssetKey.Draft(entry.rawStoneContentId, entry.designId, DraftSpriteRole.Main), out source);
            else
                source = frames[entry.transitionSequence - 1];
            if (entry.stepSprite != source || entry.path != entry.transitionPath)
            {
                entry.stepSprite = source;
                entry.path = entry.transitionPath;
                entries[index] = entry;
                changed = true;
            }
            if (!entry.transitionPath.TryValidate(entry.rawStoneContentId, entry.designId, entry.transitionSequence, true, out _))
            {
                Undo.RecordObject(entry.transitionPath, "Set Carving Path Identity");
                entry.transitionPath.ConfigureIdentity(entry.rawStoneContentId, entry.designId, entry.transitionSequence);
                EditorUtility.SetDirty(entry.transitionPath);
            }
        }

        if (changed)
        {
            Undo.RecordObject(library, "Synchronize Carving Paths With Process Art");
            library.ReplaceEntries(entries);
            EditorUtility.SetDirty(library);
        }
    }

    private static void ValidateRequiredSprite(string path, bool requireReadable, ICollection<string> errors)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            errors.Add($"Missing authored sprite: {path}");
            return;
        }
        ValidateImporter(path, sprite, requireReadable, errors);
        ValidateVisiblePixels(path, errors);
    }

    private static void ValidateSequence(
        AuthoredDesign authoredDesign,
        string stage,
        string folder,
        ICollection<string> errors)
    {
        if (!Directory.Exists(folder))
        {
            errors.Add($"{authoredDesign} / {stage}: missing folder {folder}");
            return;
        }

        var paths = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly)
            .Select(NormalizePath)
            .OrderBy(ParseSequence)
            .ToArray();
        if (paths.Length < 2)
        {
            errors.Add($"{authoredDesign} / {stage}: requires at least two numbered authored images.");
            return;
        }

        Vector2Int? expectedSize = null;
        for (var index = 0; index < paths.Length; index++)
        {
            var expectedSequence = index + 1;
            var actualSequence = ParseSequence(paths[index]);
            if (actualSequence != expectedSequence)
                errors.Add($"{authoredDesign} / {stage}: missing image {expectedSequence:D3}.png.");

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(paths[index]);
            if (sprite == null)
            {
                errors.Add($"{authoredDesign} / {stage}: image is not an imported Sprite: {paths[index]}");
                continue;
            }

            ValidateImporter(paths[index], sprite, true, errors);
            ValidateVisiblePixels(paths[index], errors);

            var size = new Vector2Int(Mathf.RoundToInt(sprite.rect.width), Mathf.RoundToInt(sprite.rect.height));
            expectedSize ??= size;
            if (size != expectedSize.Value)
                errors.Add($"{authoredDesign} / {stage}: {Path.GetFileName(paths[index])} is {size.x}x{size.y}, " +
                           $"expected {expectedSize.Value.x}x{expectedSize.Value.y}.");
        }
    }

    private static void ValidateImporter(
        string path,
        Sprite sprite,
        bool requireReadable,
        ICollection<string> errors)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
        {
            errors.Add("Missing TextureImporter: " + path);
            return;
        }

        if (importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            importer.mipmapEnabled ||
            importer.wrapMode != TextureWrapMode.Clamp ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            importer.maxTextureSize < Mathf.Max(sprite.texture.width, sprite.texture.height) ||
            (requireReadable && !importer.isReadable))
            errors.Add("Invalid authored process import settings: " + path);

        var android = importer.GetPlatformTextureSettings("Android");
        if (!android.overridden ||
            android.format != TextureImporterFormat.RGBA32 ||
            android.maxTextureSize < Mathf.Max(sprite.texture.width, sprite.texture.height))
            errors.Add("Invalid Android RGBA32 import settings: " + path);
    }

    private static void ValidateVisiblePixels(string path, ICollection<string> errors)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(path), false) ||
                !texture.GetPixels32().Any(pixel => pixel.a > 8))
                errors.Add("Authored image has no visible alpha pixels: " + path);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static int ParseSequence(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        return int.TryParse(fileName, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence)
            ? sequence
            : int.MaxValue;
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');

    private static string TryGetRawStoneImagePath(AuthoredDesign authoredDesign)
    {
        var separator = "/" + authoredDesign.RawStoneContentId + "/Inkstones/";
        var index = authoredDesign.RootPath.IndexOf(separator, StringComparison.Ordinal);
        return index < 0
            ? null
            : authoredDesign.RootPath.Substring(0, index) + "/" + authoredDesign.RawStoneContentId + ".png";
    }

    private static string PathKey(string rawStoneContentId, string designId, int transition) =>
        rawStoneContentId + "|" + designId + "|" + transition;

    private static void RepairSceneReference<T>(string scenePath) where T : MonoBehaviour
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath);
        if (catalog == null)
            throw new InvalidOperationException($"Art catalog is missing: {CatalogPath}");

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        T controller = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            controller = root.GetComponentInChildren<T>(true);
            if (controller != null) break;
        }
        if (controller == null)
            throw new InvalidOperationException($"{typeof(T).Name} is missing from {scenePath}");

        var serialized = new SerializedObject(controller);
        var property = serialized.FindProperty("artCatalog");
        if (property == null)
            throw new InvalidOperationException($"{typeof(T).Name} has no serialized artCatalog field.");
        property.objectReferenceValue = catalog;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (property.objectReferenceValue != catalog)
            throw new InvalidOperationException($"Failed to assign the art catalog in {scenePath}");
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private readonly struct AuthoredDesign
    {
        public AuthoredDesign(string rawStoneContentId, string designId, string rootPath)
        {
            RawStoneContentId = rawStoneContentId;
            DesignId = designId;
            RootPath = rootPath;
        }

        public string RawStoneContentId { get; }
        public string DesignId { get; }
        public string RootPath { get; }
        public override string ToString() => RawStoneContentId + " / " + DesignId;
    }
}
