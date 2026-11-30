using FreeAgent.Client;
using FreeAgent.Client.ConsoleSample;
using FreeAgent.Client.ConsoleSample.Samples;
using FreeAgent.Client.Samples.Shared.Turpinverse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

ConsoleRunOptions runOptions;
try
{
    runOptions = ConsoleRunOptions.Parse(args);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

FreeAgentEnvironment environment;
try
{
    environment = SampleEnvironment.Resolve();
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

var allowProductionWrites = SandboxWriteGuard.ResolveAllowProductionWrites(runOptions.AllowProductionWrites);

if (runOptions.RunAll || runOptions.SeedTurpinverse || runOptions.VerifyLinkedResources)
{
    try
    {
        SandboxWriteGuard.EnsureRunAllAllowed(environment);
    }
    catch (InvalidOperationException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

var settings = AppSettings.Load();

using var oauthClient = new FreeAgentOAuthClient(
    settings.ClientId,
    settings.ClientSecret,
    settings.RedirectUri,
    environment);

Console.WriteLine("FreeAgent.Client console sample");
Console.WriteLine($"Environment: {environment}");
ConsoleSampleStartup.WriteEnvironmentNotice(environment, allowProductionWrites);
Console.WriteLine();

OAuthTokenResponse token;
try
{
    token = await AuthBootstrap.AuthenticateAsync(
        settings,
        oauthClient,
        runAll: runOptions.RunAll || runOptions.SeedTurpinverse || runOptions.VerifyLinkedResources);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Authentication failed: {ex.Message}");
    return 1;
}

if (runOptions.BootstrapRefreshToken)
{
    try
    {
        RefreshTokenBootstrap.WriteInstructions(token);
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTurpinverseSeedServices(builder.Configuration);

builder.Services.AddSingleton(token);
builder.Services.AddSingleton(_ =>
{
    var usePacing = runOptions.RunAll || runOptions.SeedTurpinverse || runOptions.VerifyLinkedResources;
    var options = usePacing ? RunAllHttpClientOptions.Create() : null;
    return new FreeAgentClient(oauthClient, token, environment, options);
});
builder.Services.AddSingleton(new SampleRuntimeContext(environment, allowProductionWrites));
builder.Services.AddSingleton<SampleContext>();
builder.Services.AddConsoleSamples();

using var host = builder.Build();

using var scope = host.Services.CreateScope();

if (runOptions.SeedTurpinverse)
{
    var client = scope.ServiceProvider.GetRequiredService<FreeAgentClient>();
    var orchestrator = scope.ServiceProvider.GetRequiredService<TurpinverseSeedOrchestrator>();

    TurpinverseSeedRunResult seedResult;
    try
    {
        seedResult = await orchestrator.SeedAllAsync(client);
    }
    catch (TurpinverseCanonFetchException ex)
    {
        Console.Error.WriteLine($"Turpinverse canon error: {ex.Message}");
        return 1;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Turpinverse seed failed: {ex.Message}");
        return 1;
    }

    TurpinverseSeedReporter.WriteSummary(seedResult);

    if (!seedResult.Succeeded)
    {
        if (runOptions.RunAll)
        {
            Console.Error.WriteLine(
                "Turpinverse seed reported failures; continuing to --run-all (shared sandbox integration harness).");
        }
        else
        {
            return 1;
        }
    }
    else if (!runOptions.RunAll)
    {
        return 0;
    }
}

var runner = scope.ServiceProvider.GetRequiredService<ConsoleSampleRunner>();

if (runOptions.RunAll)
{
    return await runner.RunAllAsync(runOptions);
}

if (runOptions.VerifyLinkedResources)
{
    try
    {
        await runner.InvokeSampleByNameAsync(
            LinkedResourceWriteVerificationSamples.VerifySampleName);
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Linked-resource verification failed: {ex.Message}");
        return 1;
    }
}

_ = await runner.RunInteractiveAsync();
return 0;
