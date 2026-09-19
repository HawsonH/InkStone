using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Home.Contracts
{

public sealed class HomeRequest : SceneRequest
{
    public HomeRequest(string title, string subtitle)
    {
        Title = RequireText(title, nameof(title));
        Subtitle = RequireText(subtitle, nameof(subtitle));
    }

    public string Title { get; }

    public string Subtitle { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Home display text cannot be null, empty, or whitespace.", parameterName);
        }

        return value.Trim();
    }
}
}