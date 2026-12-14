using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace PowerPlatform.Samples.Plugins.Core
{
    /// <summary>
    /// Configuration of a composite-key uniqueness rule, read from the plugin step's
    /// unsecure configuration (JSON). Every property has a default, so an empty
    /// configuration targets the sample table shipped with this repository.
    /// </summary>
    /// <example>
    /// {
    ///   "entityLogicalName": "sample_identificationcode",
    ///   "primaryIdAttribute": "sample_identificationcodeid",
    ///   "keyAttributes": [ "sample_type", "sample_account" ],
    ///   "preImageAlias": "PreImage",
    ///   "maxDepth": 8,
    ///   "enableInAppNotification": false
    /// }
    /// </example>
    public sealed class UniquenessRuleConfiguration
    {
        public const string DefaultEntityLogicalName = "sample_identificationcode";
        public const string DefaultPrimaryIdAttribute = "sample_identificationcodeid";
        public const string DefaultPreImageAlias = "PreImage";

        /// <summary>
        /// Default depth ceiling. A read-only validator must still run when the
        /// operation is triggered by another plugin, a synchronous workflow or a
        /// Custom API (depth 2 or more), otherwise duplicates created by automation
        /// would bypass it. The ceiling only stops pathological chains well before
        /// the platform's own infinite-loop protection.
        /// </summary>
        public const int DefaultMaxDepth = 8;

        private static readonly string[] DefaultKeyAttributes = { "sample_type", "sample_account" };

        private UniquenessRuleConfiguration(
            string entityLogicalName,
            string primaryIdAttribute,
            IReadOnlyList<string> keyAttributes,
            string preImageAlias,
            int maxDepth,
            bool enableInAppNotification)
        {
            EntityLogicalName = entityLogicalName;
            PrimaryIdAttribute = primaryIdAttribute;
            KeyAttributes = keyAttributes;
            PreImageAlias = preImageAlias;
            MaxDepth = maxDepth;
            EnableInAppNotification = enableInAppNotification;
        }

        public string EntityLogicalName { get; }

        public string PrimaryIdAttribute { get; }

        public IReadOnlyList<string> KeyAttributes { get; }

        public string PreImageAlias { get; }

        public int MaxDepth { get; }

        /// <summary>
        /// Off by default. When on, an in-app notification is created only if the
        /// pipeline runs outside a database transaction; otherwise it would be rolled
        /// back together with the blocked operation.
        /// </summary>
        public bool EnableInAppNotification { get; }

        public static UniquenessRuleConfiguration Default
        {
            get
            {
                return new UniquenessRuleConfiguration(
                    DefaultEntityLogicalName,
                    DefaultPrimaryIdAttribute,
                    Array.AsReadOnly(DefaultKeyAttributes),
                    DefaultPreImageAlias,
                    DefaultMaxDepth,
                    false);
            }
        }

        /// <summary>Parses the unsecure configuration. Null or blank input returns <see cref="Default"/>.</summary>
        /// <exception cref="ConfigurationException">The JSON is malformed or describes an invalid rule.</exception>
        public static UniquenessRuleConfiguration Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Default;
            }

            RawConfiguration raw;
            try
            {
                var serializer = new DataContractJsonSerializer(typeof(RawConfiguration));
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    raw = (RawConfiguration)serializer.ReadObject(stream);
                }
            }
            catch (SerializationException ex)
            {
                throw new ConfigurationException("The plugin step configuration is not valid JSON.", ex);
            }

            var keyAttributes = raw.KeyAttributes == null || raw.KeyAttributes.Length == 0
                ? DefaultKeyAttributes
                : raw.KeyAttributes;

            if (keyAttributes.Any(string.IsNullOrWhiteSpace))
            {
                throw new ConfigurationException("keyAttributes must not contain empty attribute names.");
            }

            if (keyAttributes.Distinct(StringComparer.Ordinal).Count() != keyAttributes.Length)
            {
                throw new ConfigurationException("keyAttributes must not contain duplicates.");
            }

            var maxDepth = raw.MaxDepth ?? DefaultMaxDepth;
            if (maxDepth < 1)
            {
                throw new ConfigurationException("maxDepth must be greater than or equal to 1.");
            }

            return new UniquenessRuleConfiguration(
                OrDefault(raw.EntityLogicalName, DefaultEntityLogicalName),
                OrDefault(raw.PrimaryIdAttribute, DefaultPrimaryIdAttribute),
                Array.AsReadOnly(keyAttributes.ToArray()),
                OrDefault(raw.PreImageAlias, DefaultPreImageAlias),
                maxDepth,
                raw.EnableInAppNotification ?? false);
        }

        private static string OrDefault(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        [DataContract]
        private sealed class RawConfiguration
        {
            [DataMember(Name = "entityLogicalName")]
            public string EntityLogicalName { get; set; }

            [DataMember(Name = "primaryIdAttribute")]
            public string PrimaryIdAttribute { get; set; }

            [DataMember(Name = "keyAttributes")]
            public string[] KeyAttributes { get; set; }

            [DataMember(Name = "preImageAlias")]
            public string PreImageAlias { get; set; }

            [DataMember(Name = "maxDepth")]
            public int? MaxDepth { get; set; }

            [DataMember(Name = "enableInAppNotification")]
            public bool? EnableInAppNotification { get; set; }
        }
    }
}
