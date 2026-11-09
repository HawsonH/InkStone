using System;

namespace InkStone.Persistence.Contracts
{

/// <summary>主线程同步捕获、尚未序列化的一个系统存档区段。</summary>
public sealed class CapturedSaveSection
{
    public CapturedSaveSection(string key, int version, object payload)
    {
        Key = SaveContractGuards.RequireKey(key, nameof(key));
        Version = SaveContractGuards.RequirePositiveVersion(version, nameof(version));
        Payload = payload ?? throw new ArgumentNullException(nameof(payload));
    }

    public string Key { get; }

    public int Version { get; }

    public object Payload { get; }
}

/// <summary>聚合存档中一个已经编码、可长期保存的版本化区段。</summary>
public sealed class SaveSection
{
    public SaveSection(string key, int version, string payloadJson)
    {
        Key = SaveContractGuards.RequireKey(key, nameof(key));
        Version = SaveContractGuards.RequirePositiveVersion(version, nameof(version));
        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            throw new ArgumentException("存档区段内容不能为空。", nameof(payloadJson));
        }

        PayloadJson = payloadJson;
    }

    public string Key { get; }

    public int Version { get; }

    public string PayloadJson { get; }
}

internal static class SaveContractGuards
{
    public static string RequireKey(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("存档区段键不能为空。", parameterName);
        }

        return value.Trim();
    }

    public static int RequirePositiveVersion(int value, string parameterName)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "存档版本必须大于零。");
        }

        return value;
    }
}
}