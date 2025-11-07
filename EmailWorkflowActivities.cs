// Copyright (c) Microsoft. All rights reserved.

using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Activity functions that execute the MAF agent logic within the Durable Functions framework.
/// Each activity represents a step in the email processing workflow.
/// </summary>
public class EmailWorkflowActivities(AgentFactory agentFactory)
{
    private readonly AgentFactory _agentFactory = agentFactory;

    /// <summary>
    /// Activity that detects spam using the MAF spam detection agent.
    /// </summary>
    [Function(nameof(SpamDetectionActivity))]
    public async Task<DetectionResult> SpamDetectionActivity(
        [ActivityTrigger] Email email,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(SpamDetectionActivity));
        logger.LogInformation("Processing email {EmailId} for spam detection", email.EmailId);

        // Create and invoke the MAF agent
        var agent = _agentFactory.CreateSpamDetectionAgent();
        var response = await agent.RunAsync(email.EmailContent);
        var detectionResult = JsonSerializer.Deserialize<DetectionResult>(response.Text);

        detectionResult!.EmailId = email.EmailId;
        logger.LogInformation("Email {EmailId} - IsSpam: {IsSpam}", email.EmailId, detectionResult.IsSpam);

        return detectionResult;
    }

    /// <summary>
    /// Activity that generates an email response using the MAF email assistant agent.
    /// </summary>
    [Function(nameof(EmailAssistantActivity))]
    public async Task<EmailResponse> EmailAssistantActivity(
        [ActivityTrigger] Email email,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(EmailAssistantActivity));
        logger.LogInformation("Generating response for email {EmailId}", email.EmailId);

        // Create and invoke the MAF agent
        var agent = _agentFactory.CreateEmailAssistantAgent();
        var response = await agent.RunAsync(email.EmailContent);
        var emailResponse = JsonSerializer.Deserialize<EmailResponse>(response.Text);

        emailResponse!.EmailId = email.EmailId;
        logger.LogInformation("Generated response for email {EmailId}", email.EmailId);

        return emailResponse;
    }

    /// <summary>
    /// Activity that simulates sending an email.
    /// </summary>
    [Function(nameof(SendEmailActivity))]
    public Task<string> SendEmailActivity(
        [ActivityTrigger] EmailResponse emailResponse,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(SendEmailActivity));
        logger.LogInformation("Sending email response for {EmailId}", emailResponse.EmailId);

        var result = $"Email sent: {emailResponse.Response}";
        return Task.FromResult(result);
    }

    /// <summary>
    /// Activity that handles spam emails.
    /// </summary>
    [Function(nameof(HandleSpamActivity))]
    public Task<string> HandleSpamActivity(
        [ActivityTrigger] DetectionResult detectionResult,
        FunctionContext executionContext)
    {
        var logger = executionContext.GetLogger(nameof(HandleSpamActivity));
        logger.LogInformation("Handling spam email {EmailId}", detectionResult.EmailId);

        var result = $"Email marked as spam: {detectionResult.Reason}";
        return Task.FromResult(result);
    }
}
