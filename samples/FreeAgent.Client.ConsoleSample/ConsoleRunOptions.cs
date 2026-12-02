namespace FreeAgent.Client.ConsoleSample;

/// <summary>
/// Command-line options for the console sample runner.
/// </summary>
internal sealed class ConsoleRunOptions
{
    /// <summary>When <see langword="true"/>, runs every registered example without the interactive menu.</summary>
    public bool RunAll { get; init; }

    /// <summary>
    /// Optional category filters for <see cref="RunAll"/>. When empty, every category runs.
    /// Repeat <c>--category</c> to run more than one (for example <c>Contacts</c> and <c>Invoices</c>).
    /// </summary>
    public IReadOnlyList<string> CategoryFilters { get; init; } = [];

    /// <summary>
    /// When <see langword="true"/>, runs interactive OAuth once and prints the refresh token for CI setup.
    /// </summary>
    public bool BootstrapRefreshToken { get; init; }

    /// <summary>
    /// When <see langword="true"/>, seeds all supported Turpinverse canon data before exiting or running <see cref="RunAll"/>.
    /// </summary>
    public bool SeedTurpinverse { get; init; }

    /// <summary>
    /// When <see langword="true"/>, interactive mutating examples may run on non-sandbox environments.
    /// Ignored for <see cref="RunAll"/>.
    /// </summary>
    public bool AllowProductionWrites { get; init; }

    /// <summary>
    /// When <see langword="true"/>, runs the linked-resource sandbox verification harness (issue #134).
    /// </summary>
    public bool VerifyLinkedResources { get; init; }

    /// <summary>
    /// Parses command-line arguments for console sample options.
    /// </summary>
    /// <param name="args">Application arguments.</param>
    /// <returns>Parsed options.</returns>
    public static ConsoleRunOptions Parse(string[] args)
    {
        var runAll = false;
        var bootstrapRefreshToken = false;
        var allowProductionWrites = false;
        var seedTurpinverse = false;
        var verifyLinkedResources = false;
        var categoryFilters = new List<string>();

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            if (arg is "--verify-linked-resources")
            {
                verifyLinkedResources = true;
                continue;
            }

            if (arg is "--run-all" or "-a")
            {
                runAll = true;
                continue;
            }

            if (arg is "--bootstrap-refresh-token" or "-b")
            {
                bootstrapRefreshToken = true;
                continue;
            }

            if (arg is "--allow-production-writes")
            {
                allowProductionWrites = true;
                continue;
            }

            if (arg is "--seed-turpinverse")
            {
                seedTurpinverse = true;
                continue;
            }

            if (arg is "--category" or "-c")
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    throw new InvalidOperationException("--category requires a value (for example --category Contacts).");
                }

                categoryFilters.Add(args[++i].Trim());
            }
        }

        if (categoryFilters.Count > 0 && !runAll)
        {
            throw new InvalidOperationException("--category requires --run-all.");
        }

        if (bootstrapRefreshToken && runAll)
        {
            throw new InvalidOperationException("--bootstrap-refresh-token cannot be combined with --run-all.");
        }

        if (bootstrapRefreshToken && seedTurpinverse)
        {
            throw new InvalidOperationException("--bootstrap-refresh-token cannot be combined with --seed-turpinverse.");
        }

        if (allowProductionWrites && runAll)
        {
            throw new InvalidOperationException("--allow-production-writes cannot be combined with --run-all.");
        }

        if (allowProductionWrites && seedTurpinverse)
        {
            throw new InvalidOperationException("--allow-production-writes cannot be combined with --seed-turpinverse.");
        }

        if (verifyLinkedResources && runAll)
        {
            throw new InvalidOperationException("--verify-linked-resources cannot be combined with --run-all.");
        }

        if (verifyLinkedResources && seedTurpinverse)
        {
            throw new InvalidOperationException("--verify-linked-resources cannot be combined with --seed-turpinverse.");
        }

        if (verifyLinkedResources && bootstrapRefreshToken)
        {
            throw new InvalidOperationException("--verify-linked-resources cannot be combined with --bootstrap-refresh-token.");
        }

        if (verifyLinkedResources && allowProductionWrites)
        {
            throw new InvalidOperationException("--verify-linked-resources cannot be combined with --allow-production-writes.");
        }

        return new ConsoleRunOptions
        {
            RunAll = runAll,
            BootstrapRefreshToken = bootstrapRefreshToken,
            AllowProductionWrites = allowProductionWrites,
            SeedTurpinverse = seedTurpinverse,
            CategoryFilters = categoryFilters,
            VerifyLinkedResources = verifyLinkedResources,
        };
    }
}
