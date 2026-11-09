using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InkStone.Global.Runtime.Navigation;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace InkStone.WeChat.Cloud
{
    // Not selected by Bootstrap until the SDK probe, lightweight art index and
    // first-package dependency audit pass. Existing navigation contracts stay intact.
    public sealed class RemotePageSceneLoader : ISceneLoader, IDisposable
    {
        private readonly string _catalogUrl;
        private readonly Dictionary<int, AsyncOperationHandle<SceneInstance>> _scenes = new Dictionary<int, AsyncOperationHandle<SceneInstance>>();
        private Task<IResourceLocator> _catalog;
        private AsyncOperationHandle<IResourceLocator> _catalogHandle;
        private bool _disposed;
        public string ContentVersion { get; }

        public RemotePageSceneLoader(string httpsBaseUrl, string contentVersion, string catalogFile)
        {
            if (!Uri.TryCreate(httpsBaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
                throw new ArgumentException("A credential-free HTTPS base URL is required.", nameof(httpsBaseUrl));
            RequireSegment(contentVersion);
            RequireSegment(catalogFile);
            ContentVersion = contentVersion;
            _catalogUrl = httpsBaseUrl.TrimEnd('/') + "/" + contentVersion + "/WebGL/" + catalogFile;
        }

        public async Task<Scene> LoadAdditiveAsync(string sceneLocation)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(RemotePageSceneLoader));
            if (string.IsNullOrWhiteSpace(sceneLocation)) throw new ArgumentException("Scene location is required.", nameof(sceneLocation));
            if (_catalog == null || _catalog.IsFaulted || _catalog.IsCanceled) _catalog = LoadCatalogAsync();
            var locator = await _catalog;
            if (!locator.Locate(sceneLocation, typeof(SceneInstance), out var locations) || locations.Count != 1)
                throw new InvalidOperationException("Page is missing or ambiguous in the pinned resource version: " + sceneLocation);
            var handle = Addressables.LoadSceneAsync(locations[0], LoadSceneMode.Additive, true);
            try
            {
                var instance = await Await(handle);
                _scenes.Add(instance.Scene.handle, handle);
                return instance.Scene;
            }
            catch
            {
                if (handle.IsValid()) Addressables.Release(handle);
                throw;
            }
        }

        public async Task UnloadAsync(Scene scene)
        {
            if (!_scenes.TryGetValue(scene.handle, out var handle)) return;
            var operation = Addressables.UnloadSceneAsync(handle, false);
            try { await Await(operation); _scenes.Remove(scene.handle); }
            finally { if (operation.IsValid()) Addressables.Release(operation); }
        }

        public void Dispose()
        {
            if (_scenes.Count != 0) throw new InvalidOperationException("Unload all remote pages before disposing their pinned catalog.");
            if (_catalog != null && !_catalog.IsCompleted) throw new InvalidOperationException("Wait for the in-flight catalog before disposal.");
            if (_catalogHandle.IsValid())
            {
                if (_catalogHandle.Status == AsyncOperationStatus.Succeeded) Addressables.RemoveResourceLocator(_catalogHandle.Result);
                Addressables.Release(_catalogHandle);
            }
            _disposed = true;
        }

        private async Task<IResourceLocator> LoadCatalogAsync()
        {
            _catalogHandle = Addressables.LoadContentCatalogAsync(_catalogUrl, false);
            try { return await Await(_catalogHandle); }
            catch
            {
                if (_catalogHandle.IsValid()) Addressables.Release(_catalogHandle);
                _catalog = null;
                throw;
            }
        }

        // AsyncOperationHandle.Task is not used: WebGL completion stays on the
        // Unity event loop and does not rely on desktop worker threads.
        private static Task<T> Await<T>(AsyncOperationHandle<T> handle)
        {
            if (handle.IsDone) return Finish(handle);
            var completion = new TaskCompletionSource<T>();
            handle.Completed += result =>
            {
                if (result.Status == AsyncOperationStatus.Succeeded) completion.TrySetResult(result.Result);
                else completion.TrySetException(result.OperationException ?? new InvalidOperationException("Remote resource operation failed."));
            };
            return completion.Task;
        }

        private static Task<T> Finish<T>(AsyncOperationHandle<T> handle) => handle.Status == AsyncOperationStatus.Succeeded
            ? Task.FromResult(handle.Result)
            : Task.FromException<T>(handle.OperationException ?? new InvalidOperationException("Remote resource operation failed."));
        private static void RequireSegment(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 128 || value.Contains("..")) throw new ArgumentException("Invalid resource version or catalog name.");
            foreach (var character in value)
                if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z') && !(character >= '0' && character <= '9') && character != '-' && character != '_' && character != '.')
                    throw new ArgumentException("Invalid resource version or catalog name.");
        }
    }
}
