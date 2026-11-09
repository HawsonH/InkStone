using System;
using System.Collections.Generic;

namespace InkStone.SceneModules.Contracts.Common
{
internal static class ContractGuards
{
    public static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("必填文本不能为空。", parameterName);
        }

        return value.Trim();
    }

    public static string OptionalText(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static IReadOnlyList<T> CopyNotNull<T>(IEnumerable<T> source, string parameterName)
        where T : class
    {
        if (source == null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var copy = new List<T>();
        foreach (var item in source)
        {
            if (item == null)
            {
                throw new ArgumentException("场景快照集合不能包含空项目。", parameterName);
            }

            copy.Add(item);
        }

        return copy.AsReadOnly();
    }

    public static void EnsureNonNegative(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "数值不能小于零。");
        }
    }

    public static void EnsureScore(int value, string parameterName)
    {
        if (value < 0 || value > 100)
        {
            throw new ArgumentOutOfRangeException(parameterName, "工序得分必须处于 0 到 100 之间。");
        }
    }

    public static void EnsureDefined<T>(T value, string parameterName) where T : struct
    {
        if (!Enum.IsDefined(typeof(T), value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "枚举值未定义。");
        }
    }
}
}