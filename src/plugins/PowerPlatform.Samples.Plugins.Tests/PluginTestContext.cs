using System;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using NSubstitute;

namespace PowerPlatform.Samples.Plugins.Tests
{
    /// <summary>
    /// Minimal hand-built Dataverse execution context: substitutes for the SDK
    /// interfaces plus an in-memory list of the records "already in Dataverse"
    /// that RetrieveMultiple answers from.
    /// </summary>
    internal sealed class PluginTestContext
    {
        public static readonly Guid CallingUserId = Guid.NewGuid();

        public PluginTestContext(string messageName, Entity target, int stage = 20, int depth = 1, bool isInTransaction = true)
        {
            ExecutionContext = Substitute.For<IPluginExecutionContext>();
            ExecutionContext.MessageName.Returns(messageName);
            ExecutionContext.PrimaryEntityName.Returns(target.LogicalName);
            ExecutionContext.PrimaryEntityId.Returns(messageName == "Update" ? target.Id : Guid.Empty);
            ExecutionContext.Stage.Returns(stage);
            ExecutionContext.Depth.Returns(depth);
            ExecutionContext.IsInTransaction.Returns(isInTransaction);
            ExecutionContext.UserId.Returns(CallingUserId);
            ExecutionContext.InitiatingUserId.Returns(CallingUserId);
            ExecutionContext.InputParameters.Returns(new ParameterCollection { { "Target", target } });
            ExecutionContext.PreEntityImages.Returns(new EntityImageCollection());

            Tracing = Substitute.For<ITracingService>();
            Tracing.When(t => t.Trace(Arg.Any<string>(), Arg.Any<object[]>()))
                .Do(call => Traces.Add(string.Format(call.ArgAt<string>(0), call.ArgAt<object[]>(1))));

            Service = Substitute.For<IOrganizationService>();
            Service.RetrieveMultiple(Arg.Any<QueryBase>()).Returns(call =>
            {
                var query = call.Arg<QueryBase>() as QueryExpression;
                ExecutedQueries.Add(query);
                return new EntityCollection(ExistingRecords.FindAll(r => Matches(r, query)));
            });

            Factory = Substitute.For<IOrganizationServiceFactory>();
            Factory.CreateOrganizationService(Arg.Any<Guid?>()).Returns(Service);

            ServiceProvider = Substitute.For<IServiceProvider>();
            ServiceProvider.GetService(typeof(IPluginExecutionContext)).Returns(ExecutionContext);
            ServiceProvider.GetService(typeof(ITracingService)).Returns(Tracing);
            ServiceProvider.GetService(typeof(IOrganizationServiceFactory)).Returns(Factory);
        }

        public IPluginExecutionContext ExecutionContext { get; }

        public ITracingService Tracing { get; }

        public IOrganizationService Service { get; }

        public IOrganizationServiceFactory Factory { get; }

        public IServiceProvider ServiceProvider { get; }

        public List<Entity> ExistingRecords { get; } = new List<Entity>();

        public List<QueryExpression> ExecutedQueries { get; } = new List<QueryExpression>();

        public List<string> Traces { get; } = new List<string>();

        public PluginTestContext WithPreImage(Entity preImage, string alias = "PreImage")
        {
            ExecutionContext.PreEntityImages.Add(alias, preImage);
            return this;
        }

        public PluginTestContext WithExisting(Entity record)
        {
            ExistingRecords.Add(record);
            return this;
        }

        /// <summary>Evaluates the Equal / NotEqual conditions used by the plugin's query.</summary>
        private static bool Matches(Entity record, QueryExpression query)
        {
            if (query == null || record.LogicalName != query.EntityName)
            {
                return false;
            }

            foreach (var condition in query.Criteria.Conditions)
            {
                var actual = condition.AttributeName == record.LogicalName + "id"
                    ? record.Id
                    : SdkValues.Normalize(record.GetAttributeValue<object>(condition.AttributeName));
                var expected = condition.Values[0];

                var equal = Equals(actual, expected);
                if (condition.Operator == ConditionOperator.Equal && !equal)
                {
                    return false;
                }

                if (condition.Operator == ConditionOperator.NotEqual && equal)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
