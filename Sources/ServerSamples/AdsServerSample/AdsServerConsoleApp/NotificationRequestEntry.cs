using TwinCAT.Ads;

namespace TestServer
{
    /// <summary>
    /// Notification registered by a client.
    /// </summary>
    /// <param name="Receiver">The address the notifications are sent to.</param>
    /// <param name="IndexGroup">The requested index group.</param>
    /// <param name="IndexOffset">The requested index offset.</param>
    /// <param name="Length">The number of bytes to send.</param>
    /// <param name="Settings">The notification settings (transmission mode, cycle time, max delay).</param>
    internal sealed record NotificationRequestEntry(AmsAddress Receiver, uint IndexGroup, uint IndexOffset, int Length, NotificationSettings Settings);
}
