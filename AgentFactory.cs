// Copyright (c) Microsoft. All rights reserved.

using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Factory for creating MAF agents with proper configuration.
/// </summary>
public class AgentFactory(DefaultAzureCredential credential)
{
    private readonly DefaultAzureCredential _credential = credential;
    private readonly string _endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? throw new InvalidOperationException("AZURE_OPENAI_ENDPOINT environment variable is required.");
    private readonly string _deploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME") ?? "gpt-4o-mini";

    /// <summary>
    /// Creates a spam detection agent.
    /// </summary>
    public ChatClientAgent CreateSpamDetectionAgent()
    {
        var chatClient = new AzureOpenAIClient(new Uri(_endpoint), _credential)
            .GetChatClient(_deploymentName)
            .AsIChatClient();

        return new ChatClientAgent(
            chatClient,
            new ChatClientAgentOptions(instructions: "You are a spam detection assistant that identifies spam emails.")
            {
                ChatOptions = new()
                {
                    ResponseFormat = ChatResponseFormat.ForJsonSchema<DetectionResult>()
                }
            });
    }

    /// <summary>
    /// Creates an email assistant agent.
    /// </summary>
    public ChatClientAgent CreateEmailAssistantAgent()
    {
        var chatClient = new AzureOpenAIClient(new Uri(_endpoint), _credential)
            .GetChatClient(_deploymentName)
            .AsIChatClient();

        return new ChatClientAgent(
            chatClient,
            new ChatClientAgentOptions(instructions: "You are an email assistant that helps users draft responses to emails with professionalism.")
            {
                ChatOptions = new()
                {
                    ResponseFormat = ChatResponseFormat.ForJsonSchema<EmailResponse>()
                }
            });
    }
}
