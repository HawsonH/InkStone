using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Persistence.Contracts;

namespace InkStone.Persistence.Runtime
{

/// <summary>同目录临时文件写入、刷盘并原子替换主档，同时保留上一代备份。</summary>
public sealed class AtomicFileSaveStore : ISaveStore, ISaveQuarantineStore
{
    private readonly string _directoryPath;

    public AtomicFileSaveStore(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("存档目录不能为空。", nameof(directoryPath));
        }

        _directoryPath = Path.GetFullPath(directoryPath);
    }

    public Task WriteAsync(string slot, byte[] data, CancellationToken cancellationToken)
    {
        ValidateSlot(slot);
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        return Task.Run(() => Write(slot, data, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyList<StoredSaveCandidate>> ReadCandidatesAsync(
        string slot,
        CancellationToken cancellationToken)
    {
        ValidateSlot(slot);
        return Task.Run<IReadOnlyList<StoredSaveCandidate>>(
            () => ReadCandidates(slot, cancellationToken),
            cancellationToken);
    }

    public Task<IReadOnlyList<string>> QuarantineAsync(string slot, CancellationToken cancellationToken)
    {
        ValidateSlot(slot);
        return Task.Run<IReadOnlyList<string>>(
            () => Quarantine(slot, cancellationToken),
            cancellationToken);
    }

    private IReadOnlyList<string> Quarantine(string slot, CancellationToken cancellationToken)
    {
        var moved = new List<string>();
        var stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var extension in new[] { ".dat", ".tmp", ".bak" })
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = GetPath(slot, extension);
            if (!File.Exists(source))
            {
                continue;
            }

            var target = GetPath(slot, ".corrupt-" + stamp + extension);
            for (var attempt = 1; File.Exists(target); attempt++)
            {
                target = GetPath(slot, ".corrupt-" + stamp + "-" + attempt + extension);
            }

            File.Move(source, target);
            moved.Add(target);
        }

        return moved.AsReadOnly();
    }

    private void Write(string slot, byte[] data, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_directoryPath);

        var primaryPath = GetPath(slot, ".dat");
        var temporaryPath = GetPath(slot, ".tmp");
        var backupPath = GetPath(slot, ".bak");

        using (var stream = new FileStream(
                   temporaryPath,
                   FileMode.Create,
                   FileAccess.Write,
                   FileShare.None,
                   4096,
                   FileOptions.WriteThrough))
        {
            stream.Write(data, 0, data.Length);
            stream.Flush(true);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(primaryPath))
        {
            // File.Replace 在同一卷内原子替换，并由操作系统同时生成上一代备份。
            File.Replace(temporaryPath, primaryPath, backupPath, true);
        }
        else
        {
            File.Move(temporaryPath, primaryPath);
        }
    }

    private IReadOnlyList<StoredSaveCandidate> ReadCandidates(
        string slot,
        CancellationToken cancellationToken)
    {
        var candidates = new List<StoredSaveCandidate>();
        AddCandidate(candidates, StoredSaveKind.Primary, GetPath(slot, ".dat"), cancellationToken);
        AddCandidate(candidates, StoredSaveKind.Temporary, GetPath(slot, ".tmp"), cancellationToken);
        AddCandidate(candidates, StoredSaveKind.Backup, GetPath(slot, ".bak"), cancellationToken);
        return candidates.AsReadOnly();
    }

    private static void AddCandidate(
        ICollection<StoredSaveCandidate> candidates,
        StoredSaveKind kind,
        string path,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (File.Exists(path))
        {
            candidates.Add(new StoredSaveCandidate(kind, File.ReadAllBytes(path)));
        }
    }

    private string GetPath(string slot, string extension) => Path.Combine(_directoryPath, slot + extension);

    private static void ValidateSlot(string slot)
    {
        if (string.IsNullOrWhiteSpace(slot))
        {
            throw new ArgumentException("存档槽不能为空。", nameof(slot));
        }

        foreach (var character in slot)
        {
            if (!char.IsLetterOrDigit(character) && character != '-' && character != '_')
            {
                throw new ArgumentException("存档槽只能包含字母、数字、短横线和下划线。", nameof(slot));
            }
        }
    }
}
}
