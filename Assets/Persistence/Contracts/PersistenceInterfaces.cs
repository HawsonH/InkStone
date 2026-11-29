using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InkStone.Persistence.Contracts
{

/// <summary>业务快照与版本化存档区段之间的适配器。</summary>
public interface ISaveParticipant
{
    string SectionKey { get; }

    /// <summary>在 Unity 主线程同步捕获；实现内不得等待或执行文件 IO。</summary>
    CapturedSaveSection Capture();

    /// <summary>完整解析并验证区段，同时捕获可供补偿的当前业务状态。</summary>
    IPreparedSaveRestore PrepareRestore(SaveSection section, ISaveCodec codec);
}

/// <summary>已验证但尚未写入业务系统的恢复操作。</summary>
public interface IPreparedSaveRestore
{
    void Commit();

    void Rollback();
}

public interface ISaveCodec
{
    string SerializeSection(object payload);

    T DeserializeSection<T>(string payloadJson);

    byte[] EncodeDocument(GameSaveDocument document);

    GameSaveDocument DecodeDocument(byte[] data);
}

public interface ISaveStore
{
    Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken);

    Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(
        string slot,
        CancellationToken cancellationToken);
}

public interface IGameSaveService
{
    bool IsSavingBlocked { get; }

    /// <summary>调用时先同步捕获全部业务快照，再在后台编码和写盘。</summary>
    Task SaveAsync(CancellationToken cancellationToken = default);

    /// <summary>供应用退出阶段使用；同步完成捕获、编码和落盘。</summary>
    void SaveSynchronously();

    Task<SaveLoadResult> LoadAsync(CancellationToken cancellationToken = default);
}

/// <summary>可选的存储能力：把无法读取的存档文件改名保留，避免被后续保存覆盖。</summary>
public interface ISaveQuarantineStore
{
    /// <summary>返回被隔离后的文件路径；槽位下没有文件时返回空集合。</summary>
    Task<IReadOnlyList<string>> QuarantineAsync(string slot, CancellationToken cancellationToken);
}

public static class GameSaveServiceExtensions
{
    /// <summary>
    /// 启动时加载存档。所有存档代际都无法读取时交给 onUnreadable 记录，并以全新状态继续；
    /// 恢复提交失败等其他异常仍然向上传播。
    /// </summary>
    public static async Task<SaveLoadResult> LoadOrStartFreshAsync(
        this IGameSaveService saveService,
        Action<SaveCorruptionException> onUnreadable,
        CancellationToken cancellationToken = default)
    {
        if (saveService == null)
        {
            throw new ArgumentNullException(nameof(saveService));
        }

        try
        {
            return await saveService.LoadAsync(cancellationToken);
        }
        catch (SaveCorruptionException exception)
        {
            onUnreadable?.Invoke(exception);
            return SaveLoadResult.NotFound;
        }
    }
}

public enum StoredSaveKind
{
    Primary = 0,
    Temporary = 1,
    Backup = 2
}

public sealed class StoredSaveCandidate
{
    public StoredSaveCandidate(StoredSaveKind kind, byte[] data)
    {
        Kind = kind;
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }

    public StoredSaveKind Kind { get; }

    public byte[] Data { get; }
}

public enum SaveLoadResult
{
    NotFound = 0,
    LoadedPrimary = 1,
    RecoveredTemporary = 2,
    RecoveredBackup = 3
}
}
