using PowerPlatform.Samples.Plugins.Core;
using Xunit;

namespace PowerPlatform.Samples.Plugins.Core.Tests;

public class InAppNotificationPolicyTests
{
    [Theory]
    [InlineData(false, false, NotificationDecision.SkipDisabled)]
    [InlineData(false, true, NotificationDecision.SkipDisabled)]
    [InlineData(true, true, NotificationDecision.SkipInTransaction)]
    [InlineData(true, false, NotificationDecision.Create)]
    public void Notification_is_created_only_when_enabled_and_outside_the_transaction(
        bool enabled, bool isInTransaction, NotificationDecision expected)
    {
        Assert.Equal(expected, InAppNotificationPolicy.Decide(enabled, isInTransaction));
    }
}
