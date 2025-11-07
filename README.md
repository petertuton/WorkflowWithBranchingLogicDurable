# Email Workflow with Azure Durable Functions and Microsoft Agent Framework

This project combines **Azure Durable Functions** with the **Microsoft Agent Framework (MAF)** to create a scalable, cloud-native email processing workflow with intelligent spam detection and automated response generation.

## Architecture

This solution uses **Azure Durable Functions** for orchestration and **MAF agents** for AI-powered email processing:

### Components

1. **HTTP Trigger** (`StartEmailWorkflow`) - Entry point to submit emails for processing
2. **Orchestrator** (`EmailWorkflowOrchestration`) - Manages the workflow with conditional branching
3. **Activity Functions** - Execute MAF agent logic:
   - `SpamDetectionActivity` - Uses MAF agent to detect spam
   - `EmailAssistantActivity` - Uses MAF agent to generate professional responses
   - `SendEmailActivity` - Simulates sending email responses
   - `HandleSpamActivity` - Handles spam emails

### Workflow Logic

```
Email Input
    ↓
Spam Detection (MAF Agent)
    ↓
Is Spam?
├─ Yes → Handle Spam Activity → Output
└─ No  → Email Assistant (MAF Agent)
           ↓
         Send Email Activity → Output
```

## Prerequisites

- .NET 9.0 SDK
- Azure Functions Core Tools v4
- Azure Storage Emulator (Azurite) or Azure Storage Account
- Azure OpenAI endpoint with a deployed model (e.g., gpt-4o-mini)
- Azure CLI (for authentication)

## Configuration

### local.settings.json

Update the `local.settings.json` file with your Azure OpenAI credentials:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AZURE_OPENAI_ENDPOINT": "https://your-endpoint.openai.azure.com/",
    "AZURE_OPENAI_DEPLOYMENT_NAME": "gpt-4o-mini"
  }
}
```

### Authentication

The project uses `DefaultAzureCredential` for authentication, which automatically tries multiple authentication methods in this order:

1. **Environment variables** (for CI/CD pipelines)
2. **Managed Identity** (when running in Azure)
3. **Visual Studio / VS Code** credentials
4. **Azure CLI** credentials
5. **Azure PowerShell** credentials

For local development, ensure you're authenticated using one of these methods. The easiest is Azure CLI:

```bash
az login
```

This approach means the same code works seamlessly both locally and when deployed to Azure without any changes.

## Running Locally

### 1. Start Azurite (Azure Storage Emulator)

```bash
# Install Azurite if not already installed
npm install -g azurite

# Start Azurite
azurite
```

### 2. Restore NuGet Packages

```bash
dotnet restore
```

### 3. Run the Function App

```bash
func start
```

Or with Visual Studio Code, press `F5` to start debugging.

## Testing the Workflow

### Start a Workflow

Send a POST request to start the email workflow:

```bash
curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d "{\"emailContent\": \"Your email content here\"}"
```

**Example with spam email:**

```bash
curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d "{\"emailContent\": \"CONGRATULATIONS! You've won $1,000,000! Click here now to claim your prize!\"}"
```

**Example with legitimate email:**

```bash
curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d "{\"emailContent\": \"Hi, I would like to schedule a meeting to discuss the project timeline. Are you available next Tuesday?\"}"
```

### Check Workflow Status

The response includes a `statusQueryUri` that you can use to check the status. Poll until the workflow completes:

```bash
# Save the response to extract the statusQueryUri
response=$(curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d '{"emailContent": "Your email here"}')

# Use the statusQueryUri and poll until completion
statusUri=$(echo $response | jq -r '.statusQueryUri')

while true; do
    status=$(curl -s $statusUri)
    runtimeStatus=$(echo $status | jq -r '.runtimeStatus')
    echo "Status: $runtimeStatus"
    
    if [ "$runtimeStatus" != "Running" ] && [ "$runtimeStatus" != "Pending" ]; then
        break
    fi
    
    sleep 2
done

echo $status | jq
```

Or in PowerShell:

```powershell
$response = Invoke-RestMethod -Uri "http://localhost:7071/api/StartEmailWorkflow" `
    -Method Post -Body '{"emailContent":"Your email here"}' `
    -ContentType "application/json"

# Check status using the statusQueryUri and poll until completion
$statusUri = $response.statusQueryUri

do {
    $status = Invoke-RestMethod -Uri $statusUri -Method Get
    Write-Host "Status: $($status.runtimeStatus)"
    
    if ($status.runtimeStatus -eq "Running" -or $status.runtimeStatus -eq "Pending") {
        Start-Sleep -Seconds 2
    }
} while ($status.runtimeStatus -ne "Completed" -and $status.runtimeStatus -ne "Failed")

$status | ConvertTo-Json
```

## Project Structure

```
├── Program.cs                      # Azure Functions host setup
├── AgentFactory.cs                 # Factory for creating MAF agents
├── EmailModels.cs                  # Data models for the workflow
├── EmailWorkflowOrchestrator.cs    # Durable Functions orchestration logic
├── EmailWorkflowActivities.cs      # Activity functions with MAF agent integration
├── host.json                       # Functions host configuration
├── local.settings.json             # Local development settings
└── Program.cs.backup               # Original console app (backup)
```

## Key Design Decisions

### Why Durable Functions + MAF?

1. **Durable Functions** provides:
   - Production-ready orchestration
   - Built-in state management
   - Automatic retry and error handling
   - Scalability and monitoring
   - Long-running workflow support

2. **MAF Agents** provide:
   - Advanced AI capabilities
   - Structured output with JSON schemas
   - Agent-specific instructions and behavior
   - Flexibility for complex AI tasks

### Architecture Benefits

- **Separation of Concerns**: Orchestration logic (Durable Functions) is separate from AI logic (MAF agents)
- **Scalability**: Each activity can scale independently
- **Maintainability**: Clear structure with single-responsibility functions
- **Monitoring**: Built-in Application Insights integration
- **Testability**: Activities can be tested independently

## Deployment to Azure

### 1. Create Azure Resources

```bash
# Create resource group
az group create --name rg-email-workflow --location eastus

# Create storage account
az storage account create \
  --name stemailworkflow \
  --resource-group rg-email-workflow \
  --location eastus \
  --sku Standard_LRS

# Create Function App
az functionapp create \
  --resource-group rg-email-workflow \
  --consumption-plan-location eastus \
  --runtime dotnet-isolated \
  --functions-version 4 \
  --name func-email-workflow \
  --storage-account stemailworkflow \
  --os-type Windows
```

### 2. Configure Application Settings

```bash
az functionapp config appsettings set \
  --name func-email-workflow \
  --resource-group rg-email-workflow \
  --settings \
    AZURE_OPENAI_ENDPOINT="https://your-endpoint.openai.azure.com/" \
    AZURE_OPENAI_DEPLOYMENT_NAME="gpt-4o-mini"
```

### 3. Deploy the Function App

```bash
func azure functionapp publish func-email-workflow
```

## Monitoring

View logs and metrics in Azure Portal:
- Application Insights for detailed telemetry
- Durable Functions monitor for workflow visualization
- Function execution logs

## Differences from Original MAF Workflow

| Aspect | Original (MAF Console) | New (Durable Functions + MAF) |
|--------|----------------------|-------------------------------|
| Runtime | Console application | Azure Function App |
| Orchestration | MAF WorkflowBuilder | Durable Functions Orchestrator |
| Execution | In-process | Distributed activities |
| State Management | MAF workflow context | Durable Functions state |
| Scalability | Single instance | Auto-scaling |
| Monitoring | Console output | Application Insights |
| Deployment | Manual | Azure Functions deployment |

## Best Practices Applied

### Azure Functions Best Practices
- ✅ Uses isolated process model (.NET 9)
- ✅ Uses extension bundles v4
- ✅ Configured with Application Insights
- ✅ Proper dependency injection
- ✅ Async/await throughout
- ✅ Structured logging

### MAF Best Practices
- ✅ Agent factory pattern for reusability
- ✅ Structured outputs with JSON schemas
- ✅ Clear agent instructions
- ✅ Proper error handling

### Durable Functions Best Practices
- ✅ Deterministic orchestration code
- ✅ Activities for non-deterministic operations
- ✅ Proper use of OrchestrationTrigger and ActivityTrigger
- ✅ Replay-safe logging

## Troubleshooting

### Common Issues

1. **Storage connection errors**: Ensure Azurite is running for local development
2. **Authentication errors**: Authenticate with Azure (e.g., `az login`) and verify Azure OpenAI access
3. **Package restore errors**: Ensure .NET 9 SDK is installed
4. **Function not found**: Rebuild the project with `dotnet build`

## License

Copyright (c) Microsoft. All rights reserved.
