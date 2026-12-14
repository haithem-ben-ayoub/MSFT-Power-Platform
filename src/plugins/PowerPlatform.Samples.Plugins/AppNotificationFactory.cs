using System;
using Microsoft.Xrm.Sdk;
using PowerPlatform.Samples.Plugins.Core;

namespace PowerPlatform.Samples.Plugins
{
    /// <summary>Builds an in-app notification (appnotification table) that links to the existing record.</summary>
    public static class AppNotificationFactory
    {
        // Platform choice values of the appnotification table.
        private const int IconTypeFailure = 100000002;
        private const int ToastTypeTimed = 200000000;
        private const int TimeToLiveSeconds = 1800;

        public static Entity Create(Guid recipientUserId, UniquenessRuleConfiguration configuration, Guid existingRecordId)
        {
            var url = "?pagetype=entityrecord&etn=" + configuration.EntityLogicalName + "&id=" + existingRecordId.ToString("D");

            // The data payload is a fixed JSON template; only a logical name and a Guid
            // are inserted, neither of which needs escaping.
            var data = "{\"actions\":[{\"title\":\"Open existing record\",\"data\":{\"url\":\"" + url
                + "\",\"navigationTarget\":\"dialog\"}}]}";

            return new Entity("appnotification")
            {
                ["title"] = DuplicateMessages.NotificationTitle,
                ["body"] = DuplicateMessages.DuplicateFound(configuration.KeyAttributes),
                ["ownerid"] = new EntityReference("systemuser", recipientUserId),
                ["icontype"] = new OptionSetValue(IconTypeFailure),
                ["toasttype"] = new OptionSetValue(ToastTypeTimed),
                ["ttlinseconds"] = TimeToLiveSeconds,
                ["data"] = data,
            };
        }
    }
}
