using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.AddressableAssets.Build;
using UnityEngine;

namespace InkStone.WeChat.Editor
{
    public static class CloudProjectBuilder
    {
        private static string Root
        {
            get
            {
                var project = Directory.GetParent(Application.dataPath).FullName;
                var delivery = Directory.GetParent(project).FullName;
                if (Path.GetFileName(project) != "unity-project" || !File.Exists(Path.Combine(delivery, "tools", "ProjectBoundary.ps1")))
                    throw new InvalidOperationException("Cloud tools may only run in the independent WeChatMiniGame/unity-project copy.");
                if (Application.unityVersion != "6000.5.0f1") throw new InvalidOperationException("Only Unity 6000.5.0f1 is approved.");
                return delivery;
            }
        }

        [MenuItem("InkStone/WeChat/Configure Remote Groups (Copy Only)")]
        public static void Configure()
        {
            var root = Root;
            var configuration = ReadConfiguration(root);
            var index = JObject.Parse(File.ReadAllText(Path.Combine(root, "cloud-release", "source-index.json")));
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                settings = AddressableAssetSettings.Create("Assets/AddressableAssetsData", "AddressableAssetSettings", true, true);
                AddressableAssetSettingsDefaultObject.Settings = settings;
            }
            var version = (string)configuration["contentVersion"];
            var baseUrl = (string)configuration["httpsBaseUrl"];
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
                throw new InvalidOperationException("Configure a credential-free HTTPS resource base URL first.");
            if (string.IsNullOrWhiteSpace(version) || version.Contains("..") || version.Any(c => !char.IsLetterOrDigit(c) && c != '-' && c != '_' && c != '.'))
                throw new InvalidOperationException("Invalid immutable content version.");
            var build = "ServerData/" + version + "/[BuildTarget]";
            settings.profileSettings.SetValue(settings.activeProfileId, "Remote.BuildPath", build);
            settings.profileSettings.SetValue(settings.activeProfileId, "Remote.LoadPath", baseUrl.TrimEnd('/') + "/" + version + "/[BuildTarget]");
            settings.BuildRemoteCatalog = true;
            settings.DisableCatalogUpdateOnStartup = true;
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, "Remote.BuildPath");
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, "Remote.LoadPath");
            foreach (var asset in index["assets"])
                AddEntry(settings, (string)asset["path"], "remote-" + ((string)asset["group"]).Replace('/', '-'));
            foreach (var scene in index["scenes"].Where(scene => !(bool)scene["local"]))
                AddEntry(settings, (string)scene["path"], "remote-scenes");
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("Remote group references configured. No scene layout was rebuilt. Resources/Bootstrap dependency audit must pass before building.");
        }

        private static void AddEntry(AddressableAssetSettings settings, string path, string groupName)
        {
            if (path.Contains("/Resources/")) return; // Reported as a build blocker below, never silently duplicated.
            var guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Missing asset: " + path);
            if (settings.FindAssetEntry(guid) != null) return; // Preserve manually assigned groups and addresses.
            var group = settings.FindGroup(groupName) ?? settings.CreateGroup(groupName, false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundle = group.GetSchema<BundledAssetGroupSchema>();
            bundle.BuildPath.SetVariableByName(settings, "Remote.BuildPath");
            bundle.LoadPath.SetVariableByName(settings, "Remote.LoadPath");
            bundle.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.AppendHash;
            bundle.UseAssetBundleCrc = true;
            bundle.UseAssetBundleCrcForCachedBundles = true;
            group.GetSchema<ContentUpdateGroupSchema>().StaticContent = true;
            settings.CreateOrMoveEntry(guid, group, false, false).address = path;
        }

        [MenuItem("InkStone/WeChat/Audit First Package (Copy Only)")]
        public static void Audit()
        {
            var root = Root;
            var bootstrap = "Assets/Bootstrap/Scenes/Bootstrap.unity";
            var heavyExtensions = new[] { ".png", ".jpg", ".ogg", ".wav", ".otf", ".ttf" };
            var startupHeavy = AssetDatabase.GetDependencies(bootstrap, true)
                .Where(path => heavyExtensions.Contains(Path.GetExtension(path).ToLowerInvariant())).ToArray();
            var resources = AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
                && path.Contains("/Resources/") && heavyExtensions.Contains(Path.GetExtension(path).ToLowerInvariant())).ToArray();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var requiredPages = JObject.Parse(File.ReadAllText(Path.Combine(root, "cloud-release", "source-index.json")))["scenes"]
                .Where(scene => !(bool)scene["local"]).Select(scene => (string)scene["path"]).ToArray();
            var missingPages = requiredPages.Where(path => settings == null || settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)) == null).ToArray();
            var report = new JObject { ["status"] = startupHeavy.Length + resources.Length + missingPages.Length == 0 ? "passed" : "blocked",
                ["unityVersion"] = Application.unityVersion, ["bootstrapHeavyDependencies"] = JArray.FromObject(startupHeavy),
                ["resourcesHeavyAssets"] = JArray.FromObject(resources), ["missingRemotePages"] = JArray.FromObject(missingPages) };
            var output = Path.Combine(root, "docs", "reports", "first-package-audit.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, report.ToString());
            if ((string)report["status"] != "passed") throw new InvalidOperationException("First-package audit blocked. Migrate lightweight catalogs and Resources in the COPY before export: " + output);
        }

        public static void Build()
        {
            var root = Root;
            var disk = new DriveInfo(Path.GetPathRoot(root));
            if (disk.AvailableFreeSpace < 20L * 1024 * 1024 * 1024) throw new InvalidOperationException("Cloud build requires at least 20 GiB free.");
            var output = Path.Combine(root, "docs", "reports", "cloud-build.json");
            File.WriteAllText(output, new JObject { ["status"] = "building", ["unityVersion"] = Application.unityVersion }.ToString());
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) throw new InvalidOperationException("Select WebGL in the COPY before building content.");
            Audit();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if (!string.IsNullOrEmpty(result.Error)) throw new InvalidOperationException(result.Error);
            File.WriteAllText(output, new JObject { ["status"] = "passed", ["unityVersion"] = Application.unityVersion,
                ["contentVersion"] = ReadConfiguration(root)["contentVersion"], ["outputPath"] = result.OutputPath }.ToString());
        }

        private static JObject ReadConfiguration(string root)
        {
            var local = Path.Combine(root, "tools", "config.local.json");
            return JObject.Parse(File.ReadAllText(File.Exists(local) ? local : Path.Combine(root, "tools", "config.example.json")));
        }
    }
}
