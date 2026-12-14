using PowerPlatform.Samples.Plugins.Core;
using Xunit;

namespace PowerPlatform.Samples.Plugins.Core.Tests;

public class UniquenessRuleConfigurationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_returns_defaults_for_empty_configuration(string? json)
    {
        var configuration = UniquenessRuleConfiguration.Parse(json!);

        Assert.Equal("sample_identificationcode", configuration.EntityLogicalName);
        Assert.Equal("sample_identificationcodeid", configuration.PrimaryIdAttribute);
        Assert.Equal(new[] { "sample_type", "sample_account" }, configuration.KeyAttributes);
        Assert.Equal("PreImage", configuration.PreImageAlias);
        Assert.Equal(8, configuration.MaxDepth);
        Assert.False(configuration.EnableInAppNotification);
    }

    [Fact]
    public void Parse_reads_every_property()
    {
        const string json = """
            {
              "entityLogicalName": "sample_contract",
              "primaryIdAttribute": "sample_contractid",
              "keyAttributes": ["sample_customer", "sample_product", "sample_year"],
              "preImageAlias": "Before",
              "maxDepth": 4,
              "enableInAppNotification": true
            }
            """;

        var configuration = UniquenessRuleConfiguration.Parse(json);

        Assert.Equal("sample_contract", configuration.EntityLogicalName);
        Assert.Equal("sample_contractid", configuration.PrimaryIdAttribute);
        Assert.Equal(new[] { "sample_customer", "sample_product", "sample_year" }, configuration.KeyAttributes);
        Assert.Equal("Before", configuration.PreImageAlias);
        Assert.Equal(4, configuration.MaxDepth);
        Assert.True(configuration.EnableInAppNotification);
    }

    [Fact]
    public void Parse_keeps_defaults_for_missing_properties()
    {
        var configuration = UniquenessRuleConfiguration.Parse("""{ "enableInAppNotification": true }""");

        Assert.Equal("sample_identificationcode", configuration.EntityLogicalName);
        Assert.Equal(8, configuration.MaxDepth);
        Assert.True(configuration.EnableInAppNotification);
    }

    [Theory]
    [InlineData("{ not json", "not valid JSON")]
    [InlineData("""{ "maxDepth": 0 }""", "maxDepth")]
    [InlineData("""{ "keyAttributes": ["a", ""] }""", "empty attribute names")]
    [InlineData("""{ "keyAttributes": ["a", "a"] }""", "duplicates")]
    public void Parse_rejects_invalid_configuration(string json, string expectedMessagePart)
    {
        var exception = Assert.Throws<ConfigurationException>(() => UniquenessRuleConfiguration.Parse(json));

        Assert.Contains(expectedMessagePart, exception.Message);
    }
}
