using System;
using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using NSubstitute;
using Xunit;

namespace PowerPlatform.Samples.Plugins.Tests
{
    public class CompositeKeyUniquenessPluginTests
    {
        private const string Table = "sample_identificationcode";
        private static readonly Guid TypeA = Guid.NewGuid();
        private static readonly Guid TypeB = Guid.NewGuid();
        private static readonly Guid AccountX = Guid.NewGuid();

        private static Entity Code(Guid? id = null, Guid? type = null, Guid? account = null)
        {
            var entity = new Entity(Table, id ?? Guid.NewGuid());
            if (type.HasValue)
            {
                entity["sample_type"] = new EntityReference("sample_type", type.Value);
            }

            if (account.HasValue)
            {
                entity["sample_account"] = new EntityReference("account", account.Value);
            }

            return entity;
        }

        [Fact]
        public void Create_without_existing_combination_is_allowed()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX))
                .WithExisting(Code(type: TypeB, account: AccountX));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Single(test.ExecutedQueries);
            test.Service.DidNotReceive().Create(Arg.Any<Entity>());
        }

        [Fact]
        public void Create_with_existing_combination_is_rejected()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX))
                .WithExisting(Code(type: TypeA, account: AccountX));

            var exception = Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));

            Assert.Equal(OperationStatus.Failed, exception.Status);
            Assert.Contains("sample_type, sample_account", exception.Message);
        }

        [Fact]
        public void Duplicate_query_reads_one_row_and_only_the_primary_key()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            var query = test.ExecutedQueries.Single();
            Assert.Equal(1, query.TopCount);
            Assert.False(query.ColumnSet.AllColumns);
            Assert.Equal(new[] { "sample_identificationcodeid" }, query.ColumnSet.Columns.ToArray());
            Assert.Contains(query.Criteria.Conditions, c => c.AttributeName == "sample_type" && TypeA.Equals(c.Values[0]));
            Assert.Contains(query.Criteria.Conditions, c => c.AttributeName == "sample_account" && AccountX.Equals(c.Values[0]));
        }

        [Fact]
        public void Duplicate_query_runs_as_system_to_see_records_the_caller_cannot_read()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            test.Factory.Received(1).CreateOrganizationService(null);
        }

        [Fact]
        public void Update_to_an_existing_combination_is_rejected_using_the_pre_image()
        {
            var id = Guid.NewGuid();
            var target = new Entity(Table, id) { ["sample_type"] = new EntityReference("sample_type", TypeA) };
            var test = new PluginTestContext("Update", target)
                .WithPreImage(Code(id, TypeB, AccountX))
                .WithExisting(Code(type: TypeA, account: AccountX));

            Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));
        }

        [Fact]
        public void Update_excludes_the_record_itself()
        {
            var id = Guid.NewGuid();
            var target = Code(id, TypeA, AccountX);
            var test = new PluginTestContext("Update", target)
                .WithPreImage(Code(id, TypeA, AccountX))
                .WithExisting(Code(id, TypeA, AccountX));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Contains(
                test.ExecutedQueries.Single().Criteria.Conditions,
                c => c.AttributeName == "sample_identificationcodeid" && c.Operator == ConditionOperator.NotEqual);
        }

        [Fact]
        public void Update_that_does_not_touch_the_key_does_not_query()
        {
            var target = new Entity(Table, Guid.NewGuid()) { ["sample_name"] = "renamed" };
            var test = new PluginTestContext("Update", target);

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Empty(test.ExecutedQueries);
        }

        [Fact]
        public void Update_of_the_key_without_pre_image_fails_with_a_registration_message()
        {
            var target = new Entity(Table, Guid.NewGuid()) { ["sample_type"] = new EntityReference("sample_type", TypeA) };
            var test = new PluginTestContext("Update", target);

            var exception = Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));

            Assert.Contains("pre-image named 'PreImage'", exception.Message);
        }

        [Fact]
        public void Incomplete_combination_is_not_checked()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Empty(test.ExecutedQueries);
        }

        [Fact]
        public void Other_tables_are_ignored()
        {
            var test = new PluginTestContext("Create", new Entity("account", Guid.NewGuid()));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Empty(test.ExecutedQueries);
        }

        [Fact]
        public void Post_operation_registration_fails_loudly()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), stage: 40);

            var exception = Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));

            Assert.Contains("PreValidation (10) or PreOperation (20)", exception.Message);
        }

        [Fact]
        public void Runs_when_triggered_by_other_automation_at_depth_two()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), depth: 2)
                .WithExisting(Code(type: TypeA, account: AccountX));

            Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));
        }

        [Fact]
        public void Stops_above_the_depth_ceiling()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), depth: 9)
                .WithExisting(Code(type: TypeA, account: AccountX));

            new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider);

            Assert.Empty(test.ExecutedQueries);
            Assert.Contains(test.Traces, t => t.Contains("SkipDepthExceeded"));
        }

        [Fact]
        public void Notification_is_disabled_by_default()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), isInTransaction: false)
                .WithExisting(Code(type: TypeA, account: AccountX));

            Assert.Throws<InvalidPluginExecutionException>(
                () => new CompositeKeyUniquenessPlugin().Execute(test.ServiceProvider));

            test.Service.DidNotReceive().Create(Arg.Any<Entity>());
        }

        [Fact]
        public void Enabled_notification_is_created_outside_the_transaction()
        {
            var existing = Code(type: TypeA, account: AccountX);
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), stage: 10, isInTransaction: false)
                .WithExisting(existing);
            var plugin = new CompositeKeyUniquenessPlugin("{ \"enableInAppNotification\": true }", null);

            Assert.Throws<InvalidPluginExecutionException>(() => plugin.Execute(test.ServiceProvider));

            test.Service.Received(1).Create(Arg.Is<Entity>(e =>
                e.LogicalName == "appnotification"
                && e.GetAttributeValue<EntityReference>("ownerid").Id == PluginTestContext.CallingUserId
                && e.GetAttributeValue<string>("data").Contains(existing.Id.ToString("D"))));
        }

        [Fact]
        public void Enabled_notification_is_skipped_inside_the_transaction()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX), isInTransaction: true)
                .WithExisting(Code(type: TypeA, account: AccountX));
            var plugin = new CompositeKeyUniquenessPlugin("{ \"enableInAppNotification\": true }", null);

            Assert.Throws<InvalidPluginExecutionException>(() => plugin.Execute(test.ServiceProvider));

            test.Service.DidNotReceive().Create(Arg.Any<Entity>());
            Assert.Contains(test.Traces, t => t.Contains("SkipInTransaction"));
        }

        [Fact]
        public void Invalid_step_configuration_fails_with_a_clear_message()
        {
            var test = new PluginTestContext("Create", Code(type: TypeA, account: AccountX));
            var plugin = new CompositeKeyUniquenessPlugin("{ \"maxDepth\": 0 }", null);

            var exception = Assert.Throws<InvalidPluginExecutionException>(() => plugin.Execute(test.ServiceProvider));

            Assert.Contains("maxDepth", exception.Message);
        }
    }
}
