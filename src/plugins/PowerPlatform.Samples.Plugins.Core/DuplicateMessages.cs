using System.Collections.Generic;

namespace PowerPlatform.Samples.Plugins.Core
{
    /// <summary>User-facing messages, kept in one place so that tests can assert on them.</summary>
    public static class DuplicateMessages
    {
        public const string NotificationTitle = "Duplicate combination";

        public static string DuplicateFound(IReadOnlyList<string> keyAttributes)
        {
            return "A record with the same combination of "
                + string.Join(", ", keyAttributes)
                + " already exists. Open the existing record instead of creating a new one.";
        }

        public static string MissingPreImage(string alias)
        {
            return "The Update step of the uniqueness plugin must be registered with a pre-image named '"
                + alias
                + "' that contains every key attribute.";
        }

        public static string InvalidStage(int stage)
        {
            return "The uniqueness plugin must be registered on the PreValidation (10) or PreOperation (20) stage, not on stage "
                + stage
                + ".";
        }
    }
}
