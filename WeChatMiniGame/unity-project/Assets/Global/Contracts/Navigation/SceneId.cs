using System;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Stable, loading-provider-independent identifier for a navigable scene module.
/// </summary>
public readonly struct SceneId : IEquatable<SceneId>
{
    public SceneId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A scene identifier cannot be null, empty, or whitespace.", nameof(value));
        }

        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;

    public bool Equals(SceneId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object obj) => obj is SceneId other && Equals(other);

    public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);

    public static bool operator ==(SceneId left, SceneId right) => left.Equals(right);

    public static bool operator !=(SceneId left, SceneId right) => !left.Equals(right);
}
}