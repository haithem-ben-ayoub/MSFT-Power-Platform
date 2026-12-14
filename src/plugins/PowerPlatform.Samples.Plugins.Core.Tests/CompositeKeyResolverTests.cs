using PowerPlatform.Samples.Plugins.Core;
using Xunit;

namespace PowerPlatform.Samples.Plugins.Core.Tests;

public class CompositeKeyResolverTests
{
    private static readonly UniquenessRuleConfiguration Configuration = UniquenessRuleConfiguration.Default;
    private static readonly Guid TypeA = Guid.NewGuid();
    private static readonly Guid TypeB = Guid.NewGuid();
    private static readonly Guid Account = Guid.NewGuid();

    private static Dictionary<string, object?> Values(params (string Key, object? Value)[] pairs) =>
        pairs.ToDictionary(p => p.Key, p => p.Value);

    private static KeyResolution Resolve(string message, Dictionary<string, object?> target, Dictionary<string, object?>? preImage = null) =>
        CompositeKeyResolver.Resolve(
            message,
            target!,
            preImage!,
            Configuration);

    [Fact]
    public void Create_with_all_key_values_is_checked()
    {
        var result = Resolve("Create", Values(("sample_type", TypeA), ("sample_account", Account), ("sample_name", "x")));

        Assert.Equal(KeyResolutionOutcome.Check, result.Outcome);
        Assert.Equal(TypeA, result.Values["sample_type"]);
        Assert.Equal(Account, result.Values["sample_account"]);
        Assert.Equal(2, result.Values.Count);
    }

    [Fact]
    public void Create_with_a_missing_key_value_is_not_checked()
    {
        var result = Resolve("Create", Values(("sample_type", TypeA)));

        Assert.Equal(KeyResolutionOutcome.SkipIncompleteKey, result.Outcome);
        Assert.Empty(result.Values);
    }

    [Fact]
    public void Update_that_does_not_touch_the_key_is_skipped_without_a_pre_image()
    {
        var result = Resolve("Update", Values(("sample_name", "renamed")));

        Assert.Equal(KeyResolutionOutcome.SkipKeyNotModified, result.Outcome);
    }

    [Fact]
    public void Update_of_one_key_attribute_is_merged_with_the_pre_image()
    {
        var result = Resolve(
            "Update",
            Values(("sample_type", TypeB)),
            Values(("sample_type", TypeA), ("sample_account", Account)));

        Assert.Equal(KeyResolutionOutcome.Check, result.Outcome);
        Assert.Equal(TypeB, result.Values["sample_type"]);
        Assert.Equal(Account, result.Values["sample_account"]);
    }

    [Fact]
    public void Update_of_one_key_attribute_without_pre_image_is_a_registration_error()
    {
        var result = Resolve("Update", Values(("sample_type", TypeB)));

        Assert.Equal(KeyResolutionOutcome.MissingPreImage, result.Outcome);
    }

    [Fact]
    public void Update_that_sets_every_key_attribute_does_not_need_a_pre_image()
    {
        var result = Resolve("Update", Values(("sample_type", TypeB), ("sample_account", Account)));

        Assert.Equal(KeyResolutionOutcome.Check, result.Outcome);
    }

    [Fact]
    public void Update_that_clears_a_key_attribute_is_not_checked()
    {
        var result = Resolve(
            "Update",
            Values(("sample_type", null)),
            Values(("sample_type", TypeA), ("sample_account", Account)));

        Assert.Equal(KeyResolutionOutcome.SkipIncompleteKey, result.Outcome);
    }

    [Fact]
    public void Update_with_a_pre_image_missing_the_other_key_attribute_is_not_checked()
    {
        var result = Resolve("Update", Values(("sample_type", TypeB)), Values());

        Assert.Equal(KeyResolutionOutcome.SkipIncompleteKey, result.Outcome);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => CompositeKeyResolver.Resolve("Create", null!, null!, Configuration));
        Assert.Throws<ArgumentNullException>(() => CompositeKeyResolver.Resolve("Create", Values()!, null!, null!));
    }
}
