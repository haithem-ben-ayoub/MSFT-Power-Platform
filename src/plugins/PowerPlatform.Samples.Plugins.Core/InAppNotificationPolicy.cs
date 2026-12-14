namespace PowerPlatform.Samples.Plugins.Core
{
    public enum NotificationDecision
    {
        Create,
        SkipDisabled,
        SkipInTransaction,
    }

    /// <summary>
    /// Decides whether an in-app notification can be created before the operation is
    /// rejected. Any write performed inside the pipeline transaction is rolled back
    /// when the plugin throws, so a notification only persists when the step runs
    /// outside the transaction (pre-validation of a top-level request).
    /// </summary>
    public static class InAppNotificationPolicy
    {
        public static NotificationDecision Decide(bool enabled, bool isInTransaction)
        {
            if (!enabled)
            {
                return NotificationDecision.SkipDisabled;
            }

            return isInTransaction ? NotificationDecision.SkipInTransaction : NotificationDecision.Create;
        }
    }
}
