using System;
using System.Collections.Generic;
using System.Linq;

namespace PowerPlatform.Samples.Plugins.Core
{
    public enum KeyResolutionOutcome
    {
        /// <summary>All key values are known and at least one is new or changed: run the duplicate query.</summary>
        Check,

        /// <summary>Update that does not touch any key attribute: the combination cannot change.</summary>
        SkipKeyNotModified,

        /// <summary>At least one key value is null: an incomplete combination is not checked.</summary>
        SkipIncompleteKey,

        /// <summary>Update that touches the key, but the step has no pre-image to read the other values.</summary>
        MissingPreImage,
    }

    public sealed class KeyResolution
    {
        internal KeyResolution(KeyResolutionOutcome outcome, IReadOnlyDictionary<string, object> values)
        {
            Outcome = outcome;
            Values = values;
        }

        public KeyResolutionOutcome Outcome { get; }

        /// <summary>Effective key values (attribute name to normalised value). Empty unless <see cref="Outcome"/> is Check.</summary>
        public IReadOnlyDictionary<string, object> Values { get; }
    }

    /// <summary>
    /// Computes the effective composite key of the record after the operation by
    /// merging the Target (new values) over the pre-image (current values).
    /// Values must already be normalised by the caller (for example a lookup
    /// reduced to its Guid), and null means "no value".
    /// </summary>
    public static class CompositeKeyResolver
    {
        private static readonly IReadOnlyDictionary<string, object> NoValues =
            new Dictionary<string, object>(0);

        public static KeyResolution Resolve(
            string messageName,
            IReadOnlyDictionary<string, object> target,
            IReadOnlyDictionary<string, object> preImage,
            UniquenessRuleConfiguration configuration)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            var isUpdate = ExecutionGuard.IsUpdate(messageName);
            var keys = configuration.KeyAttributes;

            if (isUpdate && !keys.Any(target.ContainsKey))
            {
                return new KeyResolution(KeyResolutionOutcome.SkipKeyNotModified, NoValues);
            }

            var values = new Dictionary<string, object>(keys.Count, StringComparer.Ordinal);
            foreach (var key in keys)
            {
                object value;
                if (target.TryGetValue(key, out value))
                {
                    values[key] = value;
                    continue;
                }

                if (!isUpdate)
                {
                    // Create without the attribute: the column will be empty.
                    values[key] = null;
                    continue;
                }

                if (preImage == null)
                {
                    return new KeyResolution(KeyResolutionOutcome.MissingPreImage, NoValues);
                }

                values[key] = preImage.TryGetValue(key, out value) ? value : null;
            }

            if (values.Values.Any(v => v == null))
            {
                return new KeyResolution(KeyResolutionOutcome.SkipIncompleteKey, NoValues);
            }

            return new KeyResolution(KeyResolutionOutcome.Check, values);
        }
    }
}
