using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Persistence.Contracts;

namespace InkStone.Persistence.Runtime
{

/// <summary>串行协调聚合捕获、写盘和两阶段恢复。</summary>
public sealed class SaveCoordinator : IGameSaveService, IDisposable
{
    private readonly IReadOnlyList<ISaveParticipant> _participants;
    private readonly ISaveStore _store;
    private readonly ISaveCodec _codec;
    private readonly string _slot;
    private readonly SemaphoreSlim _operationGate = new SemaphoreSlim(1, 1);
    private int _loadRequested;
    private bool _isSavingBlocked;
    private bool _isDisposed;

    public SaveCoordinator(
        IEnumerable<ISaveParticipant> participants,
        ISaveStore store,
        ISaveCodec codec,
        string slot = "autosave")
    {
        if (participants == null)
        {
            throw new ArgumentNullException(nameof(participants));
        }

        _store = store ?? throw new ArgumentNullException(nameof(store));
        _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        if (string.IsNullOrWhiteSpace(slot))
        {
            throw new ArgumentException("存档槽不能为空。", nameof(slot));
        }

        _slot = slot;
        var participantList = new List<ISaveParticipant>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var participant in participants)
        {
            if (participant == null)
            {
                throw new ArgumentException("存档参与者集合不能包含空项。", nameof(participants));
            }

            if (!keys.Add(participant.SectionKey))
            {
                throw new ArgumentException($"存档区段键重复：{participant.SectionKey}", nameof(participants));
            }

            participantList.Add(participant);
        }

        if (participantList.Count == 0)
        {
            throw new ArgumentException("至少需要一个存档参与者。", nameof(participants));
        }

        _participants = participantList.AsReadOnly();
    }

    public bool IsSavingBlocked => _isSavingBlocked;

    public Task SaveAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfUnavailableForSave();

        // 必须发生在第一次 await 之前：调用方从 Unity 主线程发起时，四个系统属于同一同步代际。
        var capturedSections = CaptureAllSections();
        return SaveCapturedAsync(capturedSections, cancellationToken);
    }

    public void SaveSynchronously()
    {
        ThrowIfUnavailableForSave();
        var capturedSections = CaptureAllSections();
        _operationGate.Wait();
        try
        {
            ThrowIfUnavailableForSave();
            var data = EncodeCapturedSections(capturedSections);
            _store.WriteAsync(_slot, data, CancellationToken.None).GetAwaiter().GetResult();
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task<SaveLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (Interlocked.CompareExchange(ref _loadRequested, 1, 0) != 0)
        {
            throw new SaveException("已有存档加载请求正在执行。");
        }

        try
        {
            await _operationGate.WaitAsync(cancellationToken);
            try
            {
                var candidates = await _store.ReadCandidatesAsync(_slot, cancellationToken);
                if (candidates.Count == 0)
                {
                    return SaveLoadResult.NotFound;
                }

                var failures = new List<Exception>();
                foreach (var candidate in candidates)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        var document = _codec.DecodeDocument(candidate.Data);
                        var prepared = PrepareDocument(document);
                        CommitPrepared(prepared);
                        return ToLoadResult(candidate.Kind);
                    }
                    catch (SaveRestoreException)
                    {
                        // Commit 已接触业务状态；即使补偿完成也不再尝试另一代存档。
                        throw;
                    }
                    catch (Exception exception) when (!(exception is OperationCanceledException))
                    {
                        failures.Add(exception);
                    }
                }

                var quarantineFailure = await TryQuarantineAsync(cancellationToken);
                if (quarantineFailure != null)
                {
                    failures.Add(quarantineFailure);
                }

                throw new SaveCorruptionException(
                    "主档、临时档和备份档均无法读取；已尝试把它们改名保留。",
                    new AggregateException(failures));
            }
            finally
            {
                _operationGate.Release();
            }
        }
        finally
        {
            Volatile.Write(ref _loadRequested, 0);
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _operationGate.Dispose();
    }

    private async Task SaveCapturedAsync(
        IReadOnlyList<CapturedSaveSection> capturedSections,
        CancellationToken cancellationToken)
    {
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfUnavailableForSave();
            var data = await Task.Run(
                    () => EncodeCapturedSections(capturedSections),
                    cancellationToken)
                .ConfigureAwait(false);
            await _store.WriteAsync(_slot, data, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private IReadOnlyList<CapturedSaveSection> CaptureAllSections()
    {
        var result = new List<CapturedSaveSection>(_participants.Count);
        foreach (var participant in _participants)
        {
            var captured = participant.Capture() ??
                           throw new SaveException($"参与者 '{participant.SectionKey}' 返回了空快照。");
            if (!string.Equals(captured.Key, participant.SectionKey, StringComparison.Ordinal))
            {
                throw new SaveException(
                    $"参与者 '{participant.SectionKey}' 捕获了不匹配的区段 '{captured.Key}'。");
            }

            result.Add(captured);
        }

        return result.AsReadOnly();
    }

    private byte[] EncodeCapturedSections(IReadOnlyList<CapturedSaveSection> capturedSections)
    {
        var sections = new List<SaveSection>(capturedSections.Count);
        foreach (var captured in capturedSections)
        {
            sections.Add(new SaveSection(
                captured.Key,
                captured.Version,
                _codec.SerializeSection(captured.Payload)));
        }

        var document = new GameSaveDocument(
            GameSaveDocument.CurrentFormatVersion,
            DateTimeOffset.UtcNow,
            sections);
        return _codec.EncodeDocument(document);
    }

    private IReadOnlyList<IPreparedSaveRestore> PrepareDocument(GameSaveDocument document)
    {
        var sectionsByKey = new Dictionary<string, SaveSection>(StringComparer.Ordinal);
        foreach (var section in document.Sections)
        {
            if (!sectionsByKey.TryAdd(section.Key, section))
            {
                throw new SaveException($"聚合存档包含重复区段：{section.Key}");
            }
        }

        var prepared = new List<IPreparedSaveRestore>(_participants.Count);
        foreach (var participant in _participants)
        {
            // 新版本新增的系统在旧存档里没有区段，保持其默认状态；存档里多出的区段（系统被移除）直接忽略。
            if (!sectionsByKey.TryGetValue(participant.SectionKey, out var section))
            {
                continue;
            }

            prepared.Add(participant.PrepareRestore(section, _codec) ??
                         throw new SaveException($"参与者 '{participant.SectionKey}' 返回了空恢复操作。"));
        }

        if (prepared.Count == 0)
        {
            throw new SaveException("聚合存档不包含任何当前游戏系统的区段。");
        }

        return prepared.AsReadOnly();
    }

    private async Task<Exception> TryQuarantineAsync(CancellationToken cancellationToken)
    {
        if (!(_store is ISaveQuarantineStore quarantineStore))
        {
            return null;
        }

        try
        {
            await quarantineStore.QuarantineAsync(_slot, cancellationToken);
            return null;
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            return exception;
        }
    }

    private void CommitPrepared(IReadOnlyList<IPreparedSaveRestore> prepared)
    {
        var lastAttemptedIndex = -1;
        try
        {
            for (var index = 0; index < prepared.Count; index++)
            {
                lastAttemptedIndex = index;
                prepared[index].Commit();
            }
        }
        catch (Exception commitException)
        {
            var rollbackFailures = new List<Exception>();
            for (var index = lastAttemptedIndex; index >= 0; index--)
            {
                try
                {
                    prepared[index].Rollback();
                }
                catch (Exception rollbackException)
                {
                    rollbackFailures.Add(rollbackException);
                }
            }

            if (rollbackFailures.Count > 0)
            {
                _isSavingBlocked = true;
                rollbackFailures.Insert(0, commitException);
                throw new SaveRestoreException(
                    "恢复存档失败且补偿不完整；已禁止继续覆盖有效存档。",
                    false,
                    new AggregateException(rollbackFailures));
            }

            throw new SaveRestoreException("恢复存档失败，业务状态已补偿。", true, commitException);
        }
    }

    private static SaveLoadResult ToLoadResult(StoredSaveKind kind)
    {
        return kind switch
        {
            StoredSaveKind.Primary => SaveLoadResult.LoadedPrimary,
            StoredSaveKind.Temporary => SaveLoadResult.RecoveredTemporary,
            StoredSaveKind.Backup => SaveLoadResult.RecoveredBackup,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    private void ThrowIfUnavailableForSave()
    {
        ThrowIfDisposed();
        if (Volatile.Read(ref _loadRequested) != 0)
        {
            throw new SaveException("存档加载期间不能发起保存。");
        }

        if (_isSavingBlocked)
        {
            throw new SavingBlockedException(
                "业务状态一致性未知，当前会话已禁止保存。",
                new InvalidOperationException("此前的存档恢复补偿未完整完成。"));
        }
    }

    private void ThrowIfDisposed()
    {
        if (_isDisposed)
        {
            throw new ObjectDisposedException(nameof(SaveCoordinator));
        }
    }
}
}
