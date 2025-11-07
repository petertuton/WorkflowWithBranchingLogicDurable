// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Azure.Identity;

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Program entry point for Azure Durable Functions with MAF integration.
/// This extends the MAF workflow project into an Azure Durable Function that orchestrates
/// the email spam detection and response workflow.
/// </summary>
public class Program
{
    public static void Main()
    {
        var host = new HostBuilder()
            .ConfigureFunctionsWorkerDefaults()
            .ConfigureServices(services =>
            {
                services.AddApplicationInsightsTelemetryWorkerService();
                services.ConfigureFunctionsApplicationInsights();
                
                // Register Azure credentials for dependency injection
                // DefaultAzureCredential tries multiple authentication methods in order:
                // 1. Environment variables (for CI/CD)
                // 2. Managed Identity (in Azure)
                // 3. Visual Studio / VS Code
                // 4. Azure CLI
                // 5. Azure PowerShell
                services.AddSingleton<DefaultAzureCredential>();
                
                // Register MAF agent services
                services.AddSingleton<AgentFactory>();
            })
            .Build();

        host.Run();
    }
}
