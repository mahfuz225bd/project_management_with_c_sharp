using CommunityToolkit.Mvvm.Messaging.Messages;

namespace Desktop.ViewModels;

/// <summary>Signals that authoritative API data changed so other open workspaces can invalidate cached views.</summary>
public sealed class ManagementDataChangedMessage(object source, string section) : ValueChangedMessage<string>(section)
{
    public object Source { get; } = source;
}
