using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Persistence.Contracts;
using UnityEngine;

namespace InkStone.Persistence.Unity
{

/// <summary>
/// 只负责定时、暂停和退出触发。业务操作与 Changed 事件不会触发保存。
/// </summary>
public sealed class GameSaveLifecycle : MonoBehaviour
{
    private IGameSaveService _saveService;
    private CancellationTokenSource _lifetime;
    private float _elapsed;
    private float _autoSaveIntervalSeconds;
    private bool _saveOnPause;
    private bool _isInitialized;

    /// <summary>由 Bootstrap 在创建业务系统与存档服务后调用。</summary>
    public void Initialize(
        IGameSaveService saveService,
        float autoSaveIntervalSeconds = 120f,
        bool saveOnPause = true)
    {
        if (_isInitialized)
        {
            throw new InvalidOperationException("存档生命周期组件不能重复初始化。");
        }

        if (autoSaveIntervalSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(autoSaveIntervalSeconds),
                "自动保存间隔必须大于零秒。");
        }

        _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
        _autoSaveIntervalSeconds = autoSaveIntervalSeconds;
        _saveOnPause = saveOnPause;
        _lifetime = new CancellationTokenSource();
        _isInitialized = true;
    }

    /// <summary>手动保存入口，与自动和退出保存共用同一协调器。</summary>
    public Task SaveManuallyAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();
        return _saveService.SaveAsync(cancellationToken);
    }

    /// <summary>流程主动退出前的同步保存入口。</summary>
    public void SaveSynchronously()
    {
        EnsureInitialized();
        SaveSynchronouslyIfAvailable();
    }

    private void Update()
    {
        if (!_isInitialized || _saveService.IsSavingBlocked)
        {
            return;
        }

        _elapsed += Time.unscaledDeltaTime;
        if (_elapsed < _autoSaveIntervalSeconds)
        {
            return;
        }

        _elapsed = 0f;
        SaveWithoutWaiting();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && _saveOnPause)
        {
            SaveSynchronouslyIfAvailable();
        }
    }

    private void OnApplicationQuit()
    {
        SaveSynchronouslyIfAvailable();
    }

    private void OnDestroy()
    {
        _lifetime?.Cancel();
        _lifetime?.Dispose();
        _lifetime = null;
    }

    private async void SaveWithoutWaiting()
    {
        try
        {
            await _saveService.SaveAsync(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime == null || _lifetime.IsCancellationRequested)
        {
            // 生命周期结束时取消定时保存属于正常流程。
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    private void SaveSynchronouslyIfAvailable()
    {
        if (!_isInitialized || _saveService.IsSavingBlocked)
        {
            return;
        }

        try
        {
            _saveService.SaveSynchronously();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    private void EnsureInitialized()
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("存档生命周期组件尚未初始化。");
        }
    }
}
}