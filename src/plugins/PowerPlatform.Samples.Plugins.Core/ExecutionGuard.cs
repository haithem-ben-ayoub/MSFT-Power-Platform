using System;

namespace PowerPlatform.Samples.Plugins.Core
{
    public enum GuardOutcome
    {
        Proceed,
        SkipUnsupportedMessage,
        SkipOtherEntity,
        SkipDepthExceeded,
        InvalidStage,
    }

    /// <summary>
    /// Decides whether the uniqueness check should run for a given execution context.
    /// </summary>
    public static class ExecutionGuard
    {
        public const string CreateMessage = "Create";
        public const string UpdateMessage = "Update";

        public static GuardOutcome Evaluate(
            string messageName,
            int stage,
            int depth,
            string primaryEntityName,
            UniquenessRuleConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (!IsCreate(messageName) && !IsUpdate(messageName))
            {
                return GuardOutcome.SkipUnsupportedMessage;
            }

            if (!string.Equals(primaryEntityName, configuration.EntityLogicalName, StringComparison.OrdinalIgnoreCase))
            {
                return GuardOutcome.SkipOtherEntity;
            }

            // A post-operation registration would find the record being created and
            // block every operation, so a wrong stage is a registration error, not a skip.
            if (stage != PipelineStage.PreValidation && stage != PipelineStage.PreOperation)
            {
                return GuardOutcome.InvalidStage;
            }

            // Not "depth > 1": the validator is read-only and must also protect against
            // duplicates created by other plugins, synchronous workflows or Custom APIs.
            if (depth > configuration.MaxDepth)
            {
                return GuardOutcome.SkipDepthExceeded;
            }

            return GuardOutcome.Proceed;
        }

        public static bool IsCreate(string messageName)
        {
            return string.Equals(messageName, CreateMessage, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsUpdate(string messageName)
        {
            return string.Equals(messageName, UpdateMessage, StringComparison.OrdinalIgnoreCase);
        }
    }
}
