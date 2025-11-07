# Quick Start Guide

## Step-by-Step Setup

### 1. Prerequisites Check

Make sure you have the following installed:

```powershell
# Check .NET version (should be 9.0 or higher)
dotnet --version

# Check Azure Functions Core Tools (should be v4)
func --version

# Check Azure CLI
az --version

# Check if Azurite is installed
npm list -g azurite
```

If anything is missing:

```powershell
# Install .NET 9 SDK
# Download from: https://dotnet.microsoft.com/download/dotnet/9.0

# Install Azure Functions Core Tools v4
npm install -g azure-functions-core-tools@4 --unsafe-perm true

# Install Azure CLI
# Download from: https://docs.microsoft.com/cli/azure/install-azure-cli

# Install Azurite
npm install -g azurite
```

### 2. Configure Azure OpenAI

Edit `local.settings.json` with your Azure OpenAI credentials:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AZURE_OPENAI_ENDPOINT": "https://YOUR-ENDPOINT.openai.azure.com/",
    "AZURE_OPENAI_DEPLOYMENT_NAME": "gpt-4o-mini"
  }
}
```

### 3. Authenticate with Azure

The project uses `DefaultAzureCredential` which supports multiple authentication methods. For local development, the easiest method is Azure CLI:

```powershell
az login
```

Alternatively, you can authenticate through:
- Visual Studio (Tools > Options > Azure Service Authentication)
- VS Code Azure extension
- Environment variables (for CI/CD)

### 4. Start Azurite (in a separate terminal)

```powershell
azurite --silent --location c:\azurite --debug c:\azurite\debug.log
```

Or simply:

```powershell
azurite
```

### 5. Run the Function App

```powershell
func start
```

You should see output like:

```
Azure Functions Core Tools
Core Tools Version:       4.x.x
Function Runtime Version: 4.x.x

Functions:
        GetWorkflowStatus: [GET] http://localhost:7071/api/workflow/{instanceId}
        StartEmailWorkflow: [POST] http://localhost:7071/api/StartEmailWorkflow
```

### 6. Test the Workflow

Open a new PowerShell terminal and test with a spam email:

```powershell
$spamEmail = @{
    emailContent = "CONGRATULATIONS! You won $1,000,000! Click here NOW!"
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Uri "http://localhost:7071/api/StartEmailWorkflow" `
    -Method Post `
    -Body $spamEmail `
    -ContentType "application/json"

# Display the response
$response | ConvertTo-Json
```

Save the `statusQueryUri` from the response, then check the status:

```powershell
# Use the statusQueryUri from the response and poll until completion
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

### 7. Test with a Legitimate Email

```powershell
$legitEmail = @{
    emailContent = "Hi, could we schedule a meeting next Tuesday to discuss the project?"
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Uri "http://localhost:7071/api/StartEmailWorkflow" `
    -Method Post `
    -Body $legitEmail `
    -ContentType "application/json"

$response | ConvertTo-Json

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

## Troubleshooting

### Error: "Connection refused" or storage errors

**Solution**: Make sure Azurite is running:

```powershell
azurite
```

### Error: "Unauthorized" when calling Azure OpenAI

**Solution**: 
1. Authenticate using one of these methods:
   - Azure CLI: `az login`
   - Visual Studio: Sign in through Tools > Options > Azure Service Authentication
   - VS Code: Sign in through Azure extension
2. Verify your endpoint URL in `local.settings.json`
3. Check that you have access to the Azure OpenAI resource
4. Ensure your account has the "Cognitive Services OpenAI User" role on the resource

### Error: Functions not found

**Solution**: Rebuild the project:

```powershell
dotnet clean
dotnet build
func start
```

### Error: Package restore issues

**Solution**: Clear NuGet cache and restore:

```powershell
dotnet nuget locals all --clear
dotnet restore
dotnet build
```

## What to Expect

### Spam Email Detection

When you submit a spam email, the workflow will:
1. Detect it as spam using the MAF agent
2. Route it to the spam handler
3. Return a result like: `"Email marked as spam: [reason]"`

### Legitimate Email Processing

When you submit a legitimate email, the workflow will:
1. Detect it as not spam
2. Generate a professional response using the MAF agent
3. Simulate sending the email
4. Return a result like: `"Email sent: [generated response]"`

## Next Steps

- Check out `TESTING.md` for more test scenarios
- Review `README.md` for deployment instructions
- Explore the code in:
  - `EmailWorkflowOrchestrator.cs` - Orchestration logic
  - `EmailWorkflowActivities.cs` - Activity functions with MAF agents
  - `AgentFactory.cs` - MAF agent creation

## Monitoring

View function logs in the terminal where `func start` is running. You'll see:
- HTTP requests
- Orchestration starts
- Activity executions
- Agent responses

For more detailed monitoring in production, use Application Insights in Azure Portal.
