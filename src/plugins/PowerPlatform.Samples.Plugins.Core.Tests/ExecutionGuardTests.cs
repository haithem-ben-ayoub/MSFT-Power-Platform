using PowerPlatform.Samples.Plugins.Core;
using Xunit;

namespace PowerPlatform.Samples.Plugins.Core.Tests;

public class ExecutionGuardTests
{
    private static readonly UniquenessRuleConfiguration Configuration = UniquenessRuleConfiguration.Default;
    private const string Entity = UniquenessRuleConfiguration.DefaultEntityLogicalName;

    [Theory]
    [InlineData("Create", PipelineStage.PreValidation)]
    [InlineData("Create", PipelineStage.PreOperation)]
    [InlineData("Update", PipelineStage.PreValidation)]
    [InlineData("update", PipelineStage.PreOperation)]
    public void Proceeds_for_supported_message_and_stage(string message, int stage)
    {
        Assert.Equal(GuardOutcome.Proceed, ExecutionGuard.Evaluate(message, stage, 1, Entity, Configuration));
    }

    [Theory]
    [InlineData("Delete")]
    [InlineData("Associate")]
    [InlineData(null)]
    public void Skips_unsupported_messages(string? message)
    {
        Assert.Equal(
            GuardOutcome.SkipUnsupportedMessage,
            ExecutionGuard.Evaluate(message!, PipelineStage.PreOperation, 1, Entity, Configuration));
    }

    [Fact]
    public void Skips_other_tables()
    {
        Assert.Equal(
            GuardOutcome.SkipOtherEntity,
            ExecutionGuard.Evaluate("Create", PipelineStage.PreOperation, 1, "account", Configuration));
    }

    [Theory]
    [InlineData(PipelineStage.MainOperation)]
    [InlineData(PipelineStage.PostOperation)]
    public void Rejects_post_operation_registrations(int stage)
    {
        Assert.Equal(GuardOutcome.InvalidStage, ExecutionGuard.Evaluate("Create", stage, 1, Entity, Configuration));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    public void Still_runs_when_triggered_by_other_automation(int depth)
    {
        // Depth 2+ means another plugin, a synchronous workflow or a Custom API created
        // or updated the record. A read-only validator must keep checking in that case.
        Assert.Equal(
            GuardOutcome.Proceed,
            ExecutionGuard.Evaluate("Create", PipelineStage.PreOperation, depth, Entity, Configuration));
    }

    [Fact]
    public void Stops_above_the_configured_depth_ceiling()
    {
        Assert.Equal(
            GuardOutcome.SkipDepthExceeded,
            ExecutionGuard.Evaluate("Create", PipelineStage.PreOperation, 9, Entity, Configuration));
    }

    [Fact]
    public void Depth_ceiling_is_configurable()
    {
        var configuration = UniquenessRuleConfiguration.Parse("""{ "maxDepth": 2 }""");

        Assert.Equal(GuardOutcome.Proceed, ExecutionGuard.Evaluate("Create", 20, 2, Entity, configuration));
        Assert.Equal(GuardOutcome.SkipDepthExceeded, ExecutionGuard.Evaluate("Create", 20, 3, Entity, configuration));
    }
}
