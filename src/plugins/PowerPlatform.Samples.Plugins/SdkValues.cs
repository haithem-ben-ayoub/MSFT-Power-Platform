using System.Collections.Generic;
using Microsoft.Xrm.Sdk;

namespace PowerPlatform.Samples.Plugins
{
    /// <summary>
    /// Converts Dataverse SDK attribute values into the plain values used by the
    /// SDK-free Core logic and by QueryExpression conditions.
    /// </summary>
    public static class SdkValues
    {
        /// <summary>
        /// Returns the key attributes present in <paramref name="entity"/>. An attribute that
        /// is present with a null value is kept (as null) because it means "cleared".
        /// </summary>
        public static IReadOnlyDictionary<string, object> Normalize(Entity entity, IEnumerable<string> keyAttributes)
        {
            var result = new Dictionary<string, object>();
            foreach (var key in keyAttributes)
            {
                if (entity.Attributes.ContainsKey(key))
                {
                    result[key] = Normalize(entity.Attributes[key]);
                }
            }

            return result;
        }

        public static object Normalize(object value)
        {
            var reference = value as EntityReference;
            if (reference != null)
            {
                return reference.Id;
            }

            var option = value as OptionSetValue;
            if (option != null)
            {
                return option.Value;
            }

            var money = value as Money;
            if (money != null)
            {
                return money.Value;
            }

            var text = value as string;
            if (text != null)
            {
                return text.Length == 0 ? null : text;
            }

            return value;
        }
    }
}
