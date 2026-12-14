using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using PowerPlatform.Samples.Plugins.Core;

namespace PowerPlatform.Samples.Plugins
{
    /// <summary>
    /// Rejects a Create or Update that would produce a second record with the same
    /// combination of key attributes (for example type + account).
    /// </summary>
    /// <remarks>
    /// Registration: Create and Update of the configured table, stage PreValidation (10)
    /// or PreOperation (20), synchronous. The Update step needs a pre-image (default
    /// alias "PreImage") containing the key attributes.
    ///
    /// This plugin is a validation and user-experience layer. It is not atomic: two
    /// concurrent requests can both pass the check. A Dataverse alternate key on the
    /// same columns is the guarantee of uniqueness (see docs/adr/0001).
    ///
    /// The class is stateless: configuration is parsed once in the constructor and
    /// never mutated, so the cached instance is safe to share between threads.
    /// </remarks>
    public sealed class CompositeKeyUniquenessPlugin : IPlugin
    {
        private readonly UniquenessRuleConfiguration _configuration;
        private readonly string _configurationError;

        public CompositeKeyUniquenessPlugin()
            : this(null, null)
        {
        }

        /// <param name="unsecureConfiguration">Optional JSON rule configuration (see <see cref="UniquenessRuleConfiguration"/>).</param>
        /// <param name="secureConfiguration">Not used.</param>
        public CompositeKeyUniquenessPlugin(string unsecureConfiguration, string secureConfiguration)
        {
            try
            {
                _configuration = UniquenessRuleConfiguration.Parse(unsecureConfiguration);
            }
            catch (ConfigurationException ex)
            {
                // Surface the error at execution time with a clear message instead of
                // failing the type instantiation with an opaque platform error.
                _configurationError = ex.Message;
            }
        }

        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null)
            {
                throw new ArgumentNullException(nameof(serviceProvider));
            }

            var tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (_configurationError != null)
            {
                tracing.Trace("Invalid step configuration: {0}", _configurationError);
                throw new InvalidPluginExecutionException(OperationStatus.Failed, _configurationError);
            }

            tracing.Trace(
                "CompositeKeyUniquenessPlugin: message={0}, entity={1}, stage={2}, depth={3}, inTransaction={4}",
                context.MessageName,
                context.PrimaryEntityName,
                context.Stage,
                context.Depth,
                context.IsInTransaction);

            var guard = ExecutionGuard.Evaluate(
                context.MessageName, context.Stage, context.Depth, context.PrimaryEntityName, _configuration);

            switch (guard)
            {
                case GuardOutcome.Proceed:
                    break;
                case GuardOutcome.InvalidStage:
                    throw new InvalidPluginExecutionException(
                        OperationStatus.Failed, DuplicateMessages.InvalidStage(context.Stage));
                default:
                    tracing.Trace("Skipped: {0}.", guard);
                    return;
            }

            var target = GetTarget(context);
            if (target == null)
            {
                tracing.Trace("Skipped: no Target entity in InputParameters.");
                return;
            }

            Entity preImage;
            context.PreEntityImages.TryGetValue(_configuration.PreImageAlias, out preImage);

            var resolution = CompositeKeyResolver.Resolve(
                context.MessageName,
                SdkValues.Normalize(target, _configuration.KeyAttributes),
                preImage == null ? null : SdkValues.Normalize(preImage, _configuration.KeyAttributes),
                _configuration);

            switch (resolution.Outcome)
            {
                case KeyResolutionOutcome.Check:
                    break;
                case KeyResolutionOutcome.MissingPreImage:
                    throw new InvalidPluginExecutionException(
                        OperationStatus.Failed, DuplicateMessages.MissingPreImage(_configuration.PreImageAlias));
                default:
                    tracing.Trace("Skipped: {0}.", resolution.Outcome);
                    return;
            }

            // The existence check runs as SYSTEM (null user id): a uniqueness rule must see
            // every record, including those the calling user is not allowed to read.
            var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            var service = factory.CreateOrganizationService(null);

            var currentId = context.PrimaryEntityId != Guid.Empty ? context.PrimaryEntityId : target.Id;
            var query = BuildDuplicateQuery(_configuration, resolution.Values, currentId);
            var existing = service.RetrieveMultiple(query).Entities.FirstOrDefault();

            if (existing == null)
            {
                tracing.Trace("No duplicate found.");
                return;
            }

            tracing.Trace("Duplicate found: {0} {1}.", _configuration.EntityLogicalName, existing.Id);

            var decision = InAppNotificationPolicy.Decide(_configuration.EnableInAppNotification, context.IsInTransaction);
            if (decision == NotificationDecision.Create)
            {
                service.Create(AppNotificationFactory.Create(
                    context.InitiatingUserId, _configuration, existing.Id));
                tracing.Trace("In-app notification created for user {0}.", context.InitiatingUserId);
            }
            else
            {
                tracing.Trace("In-app notification not created: {0}.", decision);
            }

            throw new InvalidPluginExecutionException(
                OperationStatus.Failed, DuplicateMessages.DuplicateFound(_configuration.KeyAttributes));
        }

        /// <summary>
        /// Existence query: first matching record only, primary key column only, current
        /// record excluded so that an Update re-saving the same values is not a duplicate.
        /// </summary>
        public static QueryExpression BuildDuplicateQuery(
            UniquenessRuleConfiguration configuration,
            IReadOnlyDictionary<string, object> keyValues,
            Guid currentRecordId)
        {
            var query = new QueryExpression(configuration.EntityLogicalName)
            {
                ColumnSet = new ColumnSet(configuration.PrimaryIdAttribute),
                TopCount = 1,
            };

            foreach (var key in configuration.KeyAttributes)
            {
                query.Criteria.AddCondition(key, ConditionOperator.Equal, keyValues[key]);
            }

            if (currentRecordId != Guid.Empty)
            {
                query.Criteria.AddCondition(configuration.PrimaryIdAttribute, ConditionOperator.NotEqual, currentRecordId);
            }

            return query;
        }

        private static Entity GetTarget(IPluginExecutionContext context)
        {
            object value;
            return context.InputParameters.TryGetValue("Target", out value) ? value as Entity : null;
        }
    }
}
