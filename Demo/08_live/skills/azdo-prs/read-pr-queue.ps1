param([Parameter(Mandatory)][ValidateSet('review', 'mine')][string]$Queue)

$ErrorActionPreference = 'Stop'
if ($env:AZDO_ORG -notmatch '^[a-zA-Z0-9][a-zA-Z0-9-]*$' -or [string]::IsNullOrWhiteSpace($env:AZDO_PROJECT)) {
    throw 'Set AZDO_ORG to the organization name and AZDO_PROJECT to the project name or ID.'
}
if (-not (Get-Command az -ErrorAction SilentlyContinue)) { throw 'Install Azure CLI and run az login.' }
$env:PYTHONIOENCODING = 'utf-8'
$org = "https://dev.azure.com/$env:AZDO_ORG"
$project = "$org/$([Uri]::EscapeDataString($env:AZDO_PROJECT))"

function Read-Azdo([string]$Uri, [string[]]$Query) {
    $json = & az rest --method get --uri $Uri --resource 499b84ac-1321-427f-aa17-267ca6975798 --uri-parameters @Query --only-show-errors --output json
    if ($LASTEXITCODE -ne 0) { throw "az rest failed (exit $LASTEXITCODE). Check az login and project access." }
    ($json -join "`n") | ConvertFrom-Json -Depth 50
}

$me = (Read-Azdo "$org/_apis/connectionData" 'api-version=7.1-preview.1').authenticatedUser.id -as [guid]
if (-not $me -or $me -eq [guid]::Empty) { throw 'Azure DevOps did not return a signed-in identity.' }
$role = if ($Queue -eq 'mine') { 'creatorId' } else { 'reviewerId' }
$page = Read-Azdo "$project/_apis/git/pullrequests" @('api-version=7.1', 'searchCriteria.status=active', "searchCriteria.$role=$me", '$top=21')
if ($null -eq $page.value) { throw 'Missing PR list in Azure DevOps response.' }
$items = @(foreach ($pr in ($page.value | Select-Object -First 20)) {
    $id = $pr.pullRequestId
    $policies = $null
    $policyError = $null
    if ($Queue -eq 'mine' -and !$pr.isDraft -and $pr.mergeStatus -eq 'succeeded') {
        try {
            $artifact = "vstfs:///CodeReview/CodeReviewId/$($pr.repository.project.id)/$id"
            $checks = Read-Azdo "$project/_apis/policy/evaluations" @('api-version=7.1-preview.1', "artifactId=$artifact", '$top=101')
            if ($null -eq $checks.value -or $checks.value.Count -gt 100) { throw 'Incomplete policy evaluations.' }
            $policies = @($checks.value | Where-Object { $_.configuration.isEnabled -and $_.configuration.isBlocking } |
                ForEach-Object { @{ name = $_.configuration.type.displayName; status = $_.status } })
        } catch { $policyError = $_.Exception.Message }
    }
    [ordered]@{
        id = $id; title = $pr.title; link = "$project/_git/$($pr.repository.id)/pullrequest/$id"
        draft = $pr.isDraft; mergeStatus = $pr.mergeStatus; autoComplete = [bool]$pr.autoCompleteSetBy
        myVote = ($pr.reviewers | Where-Object id -EQ $me | Select-Object -First 1).vote
        reviewers = @($pr.reviewers | Select-Object displayName, isRequired, vote)
        blockingPolicies = $policies; policyError = $policyError
    }
})
[ordered]@{ queue = $Queue; asOf = [DateTimeOffset]::UtcNow; more = $page.value.Count -gt 20; items = $items } | ConvertTo-Json -Depth 8 -Compress
