#if NET10_0
using FreeAgent.Client.ConsoleSample;

namespace FreeAgent.Client.Tests.Samples.ConsoleSample;

public class ConsoleRunOptionsTests
{
    [Fact]
    public void Parse_RunAll_SetsRunAll()
    {
        var options = ConsoleRunOptions.Parse(["--run-all"]);

        Assert.True(options.RunAll);
        Assert.Empty(options.CategoryFilters);
    }

    [Fact]
    public void Parse_CategoryWithoutRunAll_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--category", "Contacts"]));

        Assert.Contains("--run-all", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_CategoryWithRunAll_SetsCategoryFilter()
    {
        var options = ConsoleRunOptions.Parse(["--run-all", "--category", "Contacts"]);

        Assert.True(options.RunAll);
        Assert.Equal(["Contacts"], options.CategoryFilters);
    }

    [Fact]
    public void Parse_MultipleCategoriesWithRunAll_SetsAllCategoryFilters()
    {
        var options = ConsoleRunOptions.Parse(
            ["--run-all", "--category", "Contacts", "--category", "Invoices"]);

        Assert.True(options.RunAll);
        Assert.Equal(["Contacts", "Invoices"], options.CategoryFilters);
    }

    [Fact]
    public void Parse_CategoryWithoutValue_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => ConsoleRunOptions.Parse(["--category"]));
    }

    [Fact]
    public void Parse_BootstrapRefreshToken_SetsBootstrapRefreshToken()
    {
        var options = ConsoleRunOptions.Parse(["--bootstrap-refresh-token"]);

        Assert.True(options.BootstrapRefreshToken);
        Assert.False(options.RunAll);
    }

    [Fact]
    public void Parse_BootstrapRefreshTokenWithRunAll_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--bootstrap-refresh-token", "--run-all"]));

        Assert.Contains("--run-all", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_AllowProductionWrites_SetsAllowProductionWrites()
    {
        var options = ConsoleRunOptions.Parse(["--allow-production-writes"]);

        Assert.True(options.AllowProductionWrites);
        Assert.False(options.RunAll);
    }

    [Fact]
    public void Parse_AllowProductionWritesWithRunAll_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--allow-production-writes", "--run-all"]));

        Assert.Contains("--run-all", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_SeedTurpinverse_SetsSeedTurpinverse()
    {
        var options = ConsoleRunOptions.Parse(["--seed-turpinverse"]);

        Assert.True(options.SeedTurpinverse);
        Assert.False(options.RunAll);
    }

    [Fact]
    public void Parse_SeedTurpinverseWithRunAll_SetsBothFlags()
    {
        var options = ConsoleRunOptions.Parse(["--seed-turpinverse", "--run-all"]);

        Assert.True(options.SeedTurpinverse);
        Assert.True(options.RunAll);
    }

    [Fact]
    public void Parse_SeedTurpinverseWithBootstrapRefreshToken_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--seed-turpinverse", "--bootstrap-refresh-token"]));

        Assert.Contains("--bootstrap-refresh-token", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_SeedTurpinverseWithAllowProductionWrites_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--seed-turpinverse", "--allow-production-writes"]));

        Assert.Contains("--allow-production-writes", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_VerifyLinkedResources_SetsVerifyLinkedResources()
    {
        var options = ConsoleRunOptions.Parse(["--verify-linked-resources"]);

        Assert.True(options.VerifyLinkedResources);
        Assert.False(options.RunAll);
    }

    [Fact]
    public void Parse_VerifyLinkedResourcesWithRunAll_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--verify-linked-resources", "--run-all"]));

        Assert.Contains("--run-all", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_VerifyLinkedResourcesWithSeedTurpinverse_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--verify-linked-resources", "--seed-turpinverse"]));

        Assert.Contains("--seed-turpinverse", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_VerifyLinkedResourcesWithBootstrapRefreshToken_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--verify-linked-resources", "--bootstrap-refresh-token"]));

        Assert.Contains("--bootstrap-refresh-token", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_VerifyLinkedResourcesWithAllowProductionWrites_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => ConsoleRunOptions.Parse(["--verify-linked-resources", "--allow-production-writes"]));

        Assert.Contains("--allow-production-writes", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}

#endif
