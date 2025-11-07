// Copyright (c) Microsoft. All rights reserved.

using System.Text.Json.Serialization;

namespace WorkflowWithBranchingLogic;

/// <summary>
/// Represents the result of spam detection.
/// </summary>
public sealed class DetectionResult
{
    [JsonPropertyName("is_spam")]
    public bool IsSpam { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;

    [JsonIgnore]
    public string EmailId { get; set; } = string.Empty;
}

/// <summary>
/// Represents an email.
/// </summary>
public sealed class Email
{
    [JsonPropertyName("email_id")]
    public string EmailId { get; set; } = string.Empty;

    [JsonPropertyName("email_content")]
    public string EmailContent { get; set; } = string.Empty;
}

/// <summary>
/// Represents the response from the email assistant.
/// </summary>
public sealed class EmailResponse
{
    [JsonPropertyName("response")]
    public string Response { get; set; } = string.Empty;
    
    [JsonIgnore]
    public string EmailId { get; set; } = string.Empty;
}

/// <summary>
/// Input model for the email workflow orchestration.
/// </summary>
public sealed class EmailWorkflowInput
{
    public string EmailContent { get; set; } = string.Empty;
}

/// <summary>
/// Output model for the email workflow orchestration.
/// </summary>
public sealed class EmailWorkflowOutput
{
    public string Result { get; set; } = string.Empty;
    public bool WasSpam { get; set; }
    public string EmailId { get; set; } = string.Empty;
}
