# Test Emails for the Workflow

## Spam Email Example

```json
{
  "emailContent": "CONGRATULATIONS!!! You have been selected as the WINNER of our $10,000,000 lottery! To claim your prize, click this link immediately and provide your bank account details. This offer expires in 24 hours! Act now or lose your millions! This is not a scam - we are a legitimate international lottery organization. Reply with your personal information to claim your winnings!"
}
```

## Legitimate Email Example

```json
{
  "emailContent": "Hi there, I hope this email finds you well. I wanted to follow up on our discussion from last week's meeting regarding the Q4 project timeline. Could we schedule a brief call next Tuesday at 2 PM to review the deliverables and address any questions? Please let me know if this time works for you or suggest an alternative. Looking forward to hearing from you. Best regards."
}
```

## PowerShell Test Commands

### Test with Spam Email

```powershell
$spamEmail = @{
    emailContent = "CONGRATULATIONS!!! You have been selected as the WINNER of our $10,000,000 lottery! Click here now!"
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Uri "http://localhost:7071/api/StartEmailWorkflow" `
    -Method Post `
    -Body $spamEmail `
    -ContentType "application/json"

$response | ConvertTo-Json
```

### Test with Legitimate Email

```powershell
$legitEmail = @{
    emailContent = "Hi, I would like to schedule a meeting to discuss the project timeline. Are you available next Tuesday at 2 PM?"
} | ConvertTo-Json

$response = Invoke-RestMethod `
    -Uri "http://localhost:7071/api/StartEmailWorkflow" `
    -Method Post `
    -Body $legitEmail `
    -ContentType "application/json"

$response | ConvertTo-Json
```

### Check Workflow Status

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

## Bash/Curl Test Commands

### Test with Spam Email

```bash
curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d '{"emailContent": "CONGRATULATIONS!!! You have been selected as the WINNER of our $10,000,000 lottery! Click here now!"}'
```

### Test with Legitimate Email

```bash
curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d '{"emailContent": "Hi, I would like to schedule a meeting to discuss the project timeline. Are you available next Tuesday at 2 PM?"}'
```

### Check Workflow Status

```bash
# Use the statusQueryUri from the response
# First, capture the response
response=$(curl -X POST http://localhost:7071/api/StartEmailWorkflow \
  -H "Content-Type: application/json" \
  -d '{"emailContent": "Your email content here"}')

# Extract the statusQueryUri and poll until completion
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

## Expected Responses

### Spam Detection Flow

When a spam email is detected:

```json
{
  "result": "Email marked as spam: Contains typical spam indicators including excessive capitalization, urgency tactics, and requests for personal/financial information",
  "wasSpam": true,
  "emailId": "abc123..."
}
```

### Legitimate Email Flow

When a legitimate email is processed:

```json
{
  "result": "Email sent: Thank you for reaching out. I'm available for a meeting next Tuesday at 2 PM. I'll send you a calendar invite shortly. Looking forward to discussing the project timeline with you.",
  "wasSpam": false,
  "emailId": "xyz789..."
}
```
