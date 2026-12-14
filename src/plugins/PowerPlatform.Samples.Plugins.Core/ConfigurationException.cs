using System;

namespace PowerPlatform.Samples.Plugins.Core
{
    /// <summary>Raised when a plugin step is configured or registered incorrectly.</summary>
    public sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message)
            : base(message)
        {
        }

        public ConfigurationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
