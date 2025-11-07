// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Durable Functions implementation of the email workflow with branching logic.
/// This orchestrator replaces the MAF WorkflowBuilder with Durable Functions orchestration
/// while maintaining the MAF agent logic in the activity functions.
/// </summary>
public class EmailWorkflowOrchestrator
{
    /// <summary>
    /// HTTP trigger to start the email workflow orchestration.
    /// </summary>
    [Function(nameof(StartEmailWorkflow))]
    public async Task<HttpResponseData> StartEmailWorkflow(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(StartEmailWorkflow));

        // Parse the email content from the request body
        var input = await req.ReadFromJsonAsync<EmailWorkflowInput>();
        
        if (input == null || string.IsNullOrEmpty(input.EmailContent))
        {
            var badResponse = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
            await badResponse.WriteStringAsync("Please provide email content in the request body");
            return badResponse;
        }

        // Start the orchestration
        var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(EmailWorkflowOrchestration),
            input);

        logger.LogInformation("Started orchestration with ID = {InstanceId}", instanceId);

        // Return response with orchestration details
        var response = req.CreateResponse(System.Net.HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new
        {
            instanceId = instanceId,
            statusQueryUri = $"{req.Url.Scheme}://{req.Url.Authority}/runtime/webhooks/durabletask/instances/{instanceId}",
            message = "Email workflow started successfully"
        });

        return response;
    }

    /// <summary>
    /// The main orchestration function that implements the branching logic workflow.
    /// This replaces the MAF WorkflowBuilder with Durable Functions orchestration patterns.
    /// </summary>
    [Function(nameof(EmailWorkflowOrchestration))]
    public async Task<EmailWorkflowOutput> EmailWorkflowOrchestration(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var logger = context.CreateReplaySafeLogger<EmailWorkflowOrchestrator>();
        var input = context.GetInput<EmailWorkflowInput>();
        
        logger.LogInformation("Processing email workflow");

        // Create an Email object with a unique ID
        var email = new Email
        {
            EmailId = Guid.NewGuid().ToString("N"),
            EmailContent = input!.EmailContent
        };

        // Step 1: Spam Detection Activity (replaces SpamDetectionExecutor)
        var detectionResult = await context.CallActivityAsync<DetectionResult>(
            nameof(EmailWorkflowActivities.SpamDetectionActivity),
            email);

        // Step 2: Branching logic based on spam detection result
        string result;
        
        if (detectionResult.IsSpam)
        {
            // Branch 1: Handle spam (replaces HandleSpamExecutor)
            logger.LogInformation("Email {EmailId} detected as spam, routing to spam handler", email.EmailId);
            result = await context.CallActivityAsync<string>(
                nameof(EmailWorkflowActivities.HandleSpamActivity),
                detectionResult);
        }
        else
        {
            // Branch 2: Process legitimate email
            // 2a: Generate response (replaces EmailAssistantExecutor)
            logger.LogInformation("Email {EmailId} is legitimate, generating response", email.EmailId);
            var emailResponse = await context.CallActivityAsync<EmailResponse>(
                nameof(EmailWorkflowActivities.EmailAssistantActivity),
                email);

            // 2b: Send email (replaces SendEmailExecutor)
            result = await context.CallActivityAsync<string>(
                nameof(EmailWorkflowActivities.SendEmailActivity),
                emailResponse);
        }

        // Return the workflow output
        return new EmailWorkflowOutput
        {
            Result = result,
            WasSpam = detectionResult.IsSpam,
            EmailId = email.EmailId
        };
    }

    /// <summary>
    /// HTTP trigger to get the status of an orchestration instance.
    /// </summary>
    [Function(nameof(GetWorkflowStatus))]
    public async Task<HttpResponseData> GetWorkflowStatus(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "workflow/{instanceId}")] HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        string instanceId,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(GetWorkflowStatus));
        logger.LogInformation("Checking status for instance {InstanceId}", instanceId);

        var metadata = await client.GetInstanceAsync(instanceId);
        
        if (metadata == null)
        {
            var notFoundResponse = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
            await notFoundResponse.WriteStringAsync($"No instance found with ID: {instanceId}");
            return notFoundResponse;
        }

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            instanceId = metadata.InstanceId,
            runtimeStatus = metadata.RuntimeStatus.ToString(),
            createdTime = metadata.CreatedAt,
            lastUpdatedTime = metadata.LastUpdatedAt,
            output = metadata.SerializedOutput
        });

        return response;
    }
}
