using System;
using System.Collections.Generic;

namespace InkStone.Persistence.Contracts
{

/// <summary>一次同步捕获产生的完整聚合存档。</summary>
public sealed class GameSaveDocument
{
    public const int CurrentFormatVersion = 1;

    private readonly IReadOnlyList<SaveSection> _sections;

    public GameSaveDocument(
        int formatVersion,
        DateTimeOffset savedAtUtc,
        IEnumerable<SaveSection> sections)
    {
        if (formatVersion != CurrentFormatVersion)
        {
            throw new NotSupportedException($"不支持聚合存档格式版本 {formatVersion}。");
        }

        if (sections == null)
        {
            throw new ArgumentNullException(nameof(sections));
        }

        var copy = new List<SaveSection>();
        foreach (var section in sections)
        {
            copy.Add(section ?? throw new ArgumentException("聚合存档不能包含空区段。", nameof(sections)));
        }

        FormatVersion = formatVersion;
        SavedAtUtc = savedAtUtc.ToUniversalTime();
        _sections = copy.AsReadOnly();
    }

    public int FormatVersion { get; }

    public DateTimeOffset SavedAtUtc { get; }

    public IReadOnlyList<SaveSection> Sections => _sections;
}
}