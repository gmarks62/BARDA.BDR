<#
.SYNOPSIS
  After a sprint/feature solution is imported, ensure each component in that sprint solution
  is included in one of the BARDA core solutions. If missing, add it to the correct core solution.

.DESCRIPTION
  - Reads Dataverse solutioncomponents for the sprint solution
  - Builds a fast lookup set of all components that already exist in ANY core solution
  - For each sprint component not in core: routes based on componenttype (and workflow.category for componenttype=29)
  - Adds missing components using: pac solution add-solution-component
  - Fails the pipeline if an add fails

REQUIRES
  - Sys Admin privileges for the SPN/app user
  - pac CLI available (recommend: Power Platform Tool Installer task with AddToolsToPath=true)
  - Azure DevOps PowerPlatformSetConnectionVariables task (recommended) to supply TenantId/ApplicationId/ClientSecret

NOTES
  ComponentType values and RootComponentBehavior are defined on the SolutionComponent table. See Microsoft Learn.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$EnvironmentUrl,

    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$SprintSolutionUniqueName,

    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$TenantId,

    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$ApplicationId,

    [Parameter(Mandatory=$true)]
    [ValidateNotNullOrEmpty()]
    [string]$ClientSecret,

    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [string[]]$CoreSolutionUniqueNames = @(
        'BARDA1CodeBase',
        'BARDA2DataModel',
        'BARDA3Security',
        'BARDA4Workflows',
        'BARDA5ModernFlows',
        'BARDA6EnvironmentVariables',
        'BARDA7EmailTemplates',
        'BARDA8Reports',
        'BARDA9DuplicateDetectionRules',
        'BARDA10SLAs',
        'BARDA12AppSettings'
    ),

    # Env Var Value (381) is env-specific; default is to only route the Definition (380)
    [Parameter()]
    [switch]$IncludeEnvironmentVariableValues,

    # If an add fails due to dependencies/ordering, retry once using --AddRequiredComponents
    [Parameter()]
    [bool]$RetryWithAddRequiredComponents = $true,

    [Parameter()]
    [switch]$DryRun,

    # If true, unknown component types cause a hard fail instead of default routing
    [Parameter()]
    [switch]$StopOnUnknownComponentType,

    [Parameter()]
    [switch]$VerboseLogging
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
if ($VerboseLogging) { $VerbosePreference = 'Continue' } else { $VerbosePreference = 'SilentlyContinue' }

function Write-Section([string]$Title) {
    Write-Host ""
    Write-Host "============================================================"
    Write-Host $Title
    Write-Host "============================================================"
}

function Resolve-PacExePath {
    $cmd = Get-Command pac -ErrorAction SilentlyContinue
    if ($cmd -and $cmd.Source) { return $cmd.Source }

    if ($env:POWERPLATFORMTOOLS_PACCLIPATH) {
        $candidate = Join-Path $env:POWERPLATFORMTOOLS_PACCLIPATH 'pac\tools\pac.exe'
        if (Test-Path $candidate) { return $candidate }

        $candidate = Join-Path $env:POWERPLATFORMTOOLS_PACCLIPATH 'pac\tools\pac'
        if (Test-Path $candidate) { return $candidate }
    }

    throw "pac CLI not found. Run the Power Platform Tool Installer task with AddToolsToPath=true before this script."
}

function Invoke-Pac {
    param(
        [Parameter(Mandatory=$true)]
        [string]$PacExe,

        [Parameter(Mandatory=$true)]
        [string[]]$Arguments,

        [Parameter()]
        [switch]$MaskSecret
    )

    $displayArgs = $Arguments
    if ($MaskSecret) {
        $displayArgs = foreach ($a in $Arguments) {
            if ($a -eq $ClientSecret) { '***' } else { $a }
        }
    }

    Write-Host "##[command]pac $($displayArgs -join ' ')"
    & $PacExe @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "pac command failed (exit $LASTEXITCODE): pac $($displayArgs -join ' ')"
    }
}

function Get-DataverseAccessToken {
    param(
        [Parameter(Mandatory=$true)][string]$TenantId,
        [Parameter(Mandatory=$true)][string]$ClientId,
        [Parameter(Mandatory=$true)][string]$ClientSecret,
        [Parameter(Mandatory=$true)][string]$EnvironmentUrl
    )

    $tokenEndpoint = "https://login.microsoftonline.com/$TenantId/oauth2/v2.0/token"
    $scope = ($EnvironmentUrl.TrimEnd('/') + "/.default")

    $body = @{
        client_id     = $ClientId
        client_secret = $ClientSecret
        grant_type    = 'client_credentials'
        scope         = $scope
    }

    Write-Verbose "Requesting OAuth token for scope: $scope"
    $resp = Invoke-RestMethod -Method Post -Uri $tokenEndpoint -Body $body -ContentType 'application/x-www-form-urlencoded'
    if (-not $resp.access_token) { throw "Token request succeeded but no access_token was returned." }
    return $resp.access_token
}

function Resolve-DataverseApiBase {
    param(
        [Parameter(Mandatory=$true)][string]$EnvironmentUrl,
        [Parameter(Mandatory=$true)][hashtable]$Headers
    )

    $base = $EnvironmentUrl.TrimEnd('/')
    $candidates = @(
        "$base/api/data/v9.2",
        "$base/api/data/v9.1"
    )

    foreach ($candidate in $candidates) {
        try {
            Write-Verbose "Testing Dataverse Web API endpoint: $candidate"
            $testUri = "$candidate/solutions?`$select=solutionid&`$top=1"
            Invoke-RestMethod -Method Get -Uri $testUri -Headers $Headers | Out-Null
            return $candidate
        } catch {
            Write-Verbose "Failed to reach ${candidate}: $($_.Exception.Message)"
        }
    }

    throw "Unable to reach Dataverse Web API at v9.2 or v9.1 for $EnvironmentUrl."
}

function Invoke-DvGetAll {
    param(
        [Parameter(Mandatory=$true)][string]$Uri,
        [Parameter(Mandatory=$true)][hashtable]$Headers
    )

    $all = @()
    $next = $Uri
    while ($null -ne $next -and $next -ne '') {
        Write-Verbose "GET $next"
        $resp = Invoke-RestMethod -Method Get -Uri $next -Headers $Headers
        if ($resp.value) { $all += $resp.value }
        $next = $resp.'@odata.nextLink'
    }
    return $all
}

function New-ComponentKey([int]$ComponentType, [string]$ObjectId) {
    return ('{0}|{1}' -f $ComponentType, $ObjectId.Trim('{}').ToLowerInvariant())
}

Write-Section "1) Setup: pac auth + Dataverse Web API"
$pacExe = Resolve-PacExePath
Write-Verbose "Using pac: $pacExe"

# Create and select a dedicated auth profile so we don’t depend on agent cache.
$buildId = $env:BUILD_BUILDID
if (-not $buildId) { $buildId = (Get-Date).ToString("yyyyMMddHHmmss") }
$profileName = ("ADO-" + $buildId)
if ($profileName.Length -gt 30) { $profileName = $profileName.Substring(0, 30) }

Invoke-Pac -PacExe $pacExe -Arguments @(
    'auth','create',
    '--name', $profileName,
    '--environment', $EnvironmentUrl,
    '--applicationId', $ApplicationId,
    '--clientSecret', $ClientSecret,
    '--tenant', $TenantId
) -MaskSecret

Invoke-Pac -PacExe $pacExe -Arguments @('auth','select','--name',$profileName)
Invoke-Pac -PacExe $pacExe -Arguments @('auth','who')

$token = Get-DataverseAccessToken -TenantId $TenantId -ClientId $ApplicationId -ClientSecret $ClientSecret -EnvironmentUrl $EnvironmentUrl

$headers = @{
    Authorization      = "Bearer $token"
    Accept             = 'application/json'
    'OData-MaxVersion' = '4.0'
    'OData-Version'    = '4.0'
    Prefer             = 'odata.maxpagesize=5000'
}

$apiBase = Resolve-DataverseApiBase -EnvironmentUrl $EnvironmentUrl -Headers $headers
Write-Host "Dataverse Web API base: $apiBase"

Write-Section "2) Load sprint + core solution IDs"

$allSolutionNames = @($SprintSolutionUniqueName) + $CoreSolutionUniqueNames
$filter = ($allSolutionNames | ForEach-Object {
    $n = $_.Replace("'", "''")
    "uniquename eq '$n'"
}) -join ' or '

$solutionsUri = "$apiBase/solutions?`$select=solutionid,uniquename&`$filter=$([uri]::EscapeDataString($filter))"
$solutions = Invoke-DvGetAll -Uri $solutionsUri -Headers $headers

$sprintSolution = $solutions | Where-Object { $_.uniquename -eq $SprintSolutionUniqueName } | Select-Object -First 1
if (-not $sprintSolution) {
    throw "Sprint solution '$SprintSolutionUniqueName' was not found in $EnvironmentUrl. This script must run AFTER the sprint solution import."
}

$coreSolutionIdByName = @{}
foreach ($coreName in $CoreSolutionUniqueNames) {
    $sol = $solutions | Where-Object { $_.uniquename -eq $coreName } | Select-Object -First 1
    if (-not $sol) { throw "Core solution '$coreName' was not found in $EnvironmentUrl." }
    $coreSolutionIdByName[$coreName] = $sol.solutionid
}

Write-Host "Sprint solution: $($SprintSolutionUniqueName) ($($sprintSolution.solutionid))"
Write-Host "Core solutions found: $($coreSolutionIdByName.Keys.Count)"

Write-Section "3) Build core component set (fast membership test)"

$coreComponentKeys = New-Object 'System.Collections.Generic.HashSet[string]'
foreach ($coreName in $CoreSolutionUniqueNames) {
    $sid = $coreSolutionIdByName[$coreName]
    Write-Host "Loading components for core solution: $coreName"
    $uri = "$apiBase/solutioncomponents?`$select=objectid,componenttype&`$filter=_solutionid_value eq $sid"
    $rows = Invoke-DvGetAll -Uri $uri -Headers $headers
    foreach ($r in $rows) {
        if ($null -eq $r.objectid -or $null -eq $r.componenttype) { continue }
        [void]$coreComponentKeys.Add((New-ComponentKey -ComponentType ([int]$r.componenttype) -ObjectId ([string]$r.objectid)))
    }
    Write-Verbose "  $coreName components loaded: $($rows.Count)"
}
Write-Host "Total unique component keys across all core solutions: $($coreComponentKeys.Count)"

Write-Section "4) Load sprint solution components and compute ‘missing from core’"

# Child types we typically do NOT manage independently (parent captures changes).
$skipComponentTypes = New-Object 'System.Collections.Generic.HashSet[int]'
@(
    21,   # Role Privilege
    32,33,34,  # Report sub-components
    45,   # Duplicate Rule Condition
    153,  # SLA Item
    151,  # Routing Rule Item
    155,  # Convert Rule Item
    162   # Mobile Offline Profile Item
) | ForEach-Object { [void]$skipComponentTypes.Add([int]$_) }

if (-not $IncludeEnvironmentVariableValues) {
    [void]$skipComponentTypes.Add(381) # Env Var Value
}

$sprintSolutionId = $sprintSolution.solutionid
$sprintUri = "$apiBase/solutioncomponents?`$select=solutioncomponentid,objectid,componenttype,rootsolutioncomponentid&`$filter=_solutionid_value eq $sprintSolutionId"
$sprintComponents = Invoke-DvGetAll -Uri $sprintUri -Headers $headers
Write-Host "Sprint solution component rows returned: $($sprintComponents.Count)"

$missing = @()
$seenMissingKeys = New-Object 'System.Collections.Generic.HashSet[string]'

foreach ($sc in $sprintComponents) {
    $ct = [int]$sc.componenttype
    $obj = [string]$sc.objectid

    if (-not $obj) { continue }
    if ($skipComponentTypes.Contains($ct)) { continue }

    $key = New-ComponentKey -ComponentType $ct -ObjectId $obj
    if ($coreComponentKeys.Contains($key)) { continue }

    if ($seenMissingKeys.Add($key)) {
        $missing += [PSCustomObject]@{
            ComponentType = $ct
            ObjectId      = $obj
            RootSolutionComponentId = $sc.rootsolutioncomponentid
            SolutionComponentId     = $sc.solutioncomponentid
        }
    }
}

Write-Host "Components in sprint solution NOT found in ANY core solution (after skip rules): $($missing.Count)"

Write-Section "5) Load solutioncomponentdefinitions (optional fallback for unknown types)"

$componentTypeNameByValue = @{}
try {
    $defsUri = "$apiBase/solutioncomponentdefinitions?`$select=solutioncomponenttype,name"
    $defs = Invoke-DvGetAll -Uri $defsUri -Headers $headers
    foreach ($d in $defs) {
        $v = [int]$d.solutioncomponenttype
        $componentTypeNameByValue[$v] = [string]$d.name
    }
    Write-Verbose "Loaded solutioncomponentdefinitions: $($componentTypeNameByValue.Count)"
} catch {
    Write-Verbose "Could not read solutioncomponentdefinitions (continuing): $($_.Exception.Message)"
}

Write-Section "6) Routing rules (component type -> core solution)"

$staticRoute = @{
    # Data model / metadata
    1   = 'BARDA2DataModel'
    2   = 'BARDA2DataModel'
    3   = 'BARDA2DataModel'
    4   = 'BARDA2DataModel'
    5   = 'BARDA2DataModel'
    6   = 'BARDA2DataModel'
    7   = 'BARDA2DataModel'
    8   = 'BARDA2DataModel'
    9   = 'BARDA2DataModel'
    10  = 'BARDA2DataModel'
    11  = 'BARDA2DataModel'
    12  = 'BARDA2DataModel'
    13  = 'BARDA2DataModel'
    14  = 'BARDA2DataModel'
    18  = 'BARDA2DataModel'
    430 = 'BARDA2DataModel'
    431 = 'BARDA2DataModel'
    432 = 'BARDA2DataModel'

    # Security
    16  = 'BARDA3Security'
    17  = 'BARDA3Security'
    20  = 'BARDA3Security'
    70  = 'BARDA3Security'
    71  = 'BARDA3Security'

    # Modern flows / connectors
    371 = 'BARDA5ModernFlows'
    372 = 'BARDA5ModernFlows'

    # Env Vars
    380 = 'BARDA6EnvironmentVariables'
    381 = 'BARDA6EnvironmentVariables'

    # Email templates
    36  = 'BARDA7EmailTemplates'

    # Reports
    31  = 'BARDA8Reports'

    # Duplicate detection
    44  = 'BARDA9DuplicateDetectionRules'

    # SLAs
    152 = 'BARDA10SLAs'

    # App settings / UX
    24  = 'BARDA12AppSettings'
    26  = 'BARDA12AppSettings'
    48  = 'BARDA12AppSettings'
    49  = 'BARDA12AppSettings'
    50  = 'BARDA12AppSettings'
    52  = 'BARDA12AppSettings'
    53  = 'BARDA12AppSettings'
    55  = 'BARDA12AppSettings'
    59  = 'BARDA12AppSettings'
    60  = 'BARDA12AppSettings'
    62  = 'BARDA12AppSettings'
    161 = 'BARDA12AppSettings'
    300 = 'BARDA12AppSettings'

    # Code base
    61  = 'BARDA1CodeBase'
    64  = 'BARDA1CodeBase'
    66  = 'BARDA1CodeBase'
    68  = 'BARDA1CodeBase'
    90  = 'BARDA1CodeBase'
    91  = 'BARDA1CodeBase'
    92  = 'BARDA1CodeBase'
    93  = 'BARDA1CodeBase'
    95  = 'BARDA1CodeBase'
}

$workflowCategoryCache = @{}

function Get-WorkflowCategory {
    param([Parameter(Mandatory=$true)][string]$WorkflowId)

    $id = $WorkflowId.Trim('{}')
    if ($workflowCategoryCache.ContainsKey($id)) {
        return [int]$workflowCategoryCache[$id]
    }

    try {
        $wf = Invoke-RestMethod -Method Get -Uri "$apiBase/workflows($id)?`$select=category,name" -Headers $headers
        $workflowCategoryCache[$id] = [int]$wf.category
        return [int]$wf.category
    } catch {
        # Fallback if ObjectId corresponds to workflowidunique
        $q = "$apiBase/workflows?`$select=category,workflowid,workflowidunique,name&`$filter=workflowidunique eq $id"
        $rows = Invoke-DvGetAll -Uri $q -Headers $headers
        if ($rows.Count -eq 0) { throw "Unable to resolve workflow category for workflow ObjectId=$WorkflowId" }
        $workflowCategoryCache[$id] = [int]$rows[0].category
        return [int]$rows[0].category
    }
}

function Resolve-TargetCoreSolution {
    param(
        [Parameter(Mandatory=$true)][int]$ComponentType,
        [Parameter(Mandatory=$true)][string]$ObjectId
    )

    # Workflow/Flow component type: decide by workflow.category
    if ($ComponentType -eq 29) {
        $category = Get-WorkflowCategory -WorkflowId $ObjectId
        if ($category -in @(5,6,7)) { return 'BARDA5ModernFlows' } # Modern/desktop/AI flows
        return 'BARDA4Workflows'
    }

    if ($staticRoute.ContainsKey($ComponentType)) {
        return $staticRoute[$ComponentType]
    }

    # Fallback using solutioncomponentdefinitions name, if present
    $typeName = $null
    if ($componentTypeNameByValue.ContainsKey($ComponentType)) {
        $typeName = $componentTypeNameByValue[$ComponentType]
    }

    if ($typeName) {
        $n = $typeName.ToLowerInvariant()

        if ($n -match 'environmentvariable') { return 'BARDA6EnvironmentVariables' }
        if ($n -match 'emailtemplate')       { return 'BARDA7EmailTemplates' }
        if ($n -match 'report')              { return 'BARDA8Reports' }
        if ($n -match 'duplicaterule')       { return 'BARDA9DuplicateDetectionRules' }
        if ($n -match 'sla')                 { return 'BARDA10SLAs' }
        if ($n -match 'role|privilege|fieldsecurity') { return 'BARDA3Security' }
        if ($n -match 'workflow|flow|process|connector|connectionreference') { return 'BARDA5ModernFlows' }
        if ($n -match 'plugin|assembly|sdkmessage|webresource|customcontrol|control') { return 'BARDA1CodeBase' }
        if ($n -match 'entity|attribute|relationship|optionset|key|index|imageconfiguration|analytics') { return 'BARDA2DataModel' }
        if ($n -match 'form|sitemap|canvas|app|ribbon|savedquery|visual') { return 'BARDA12AppSettings' }
    }

    $msg = "No routing rule for component type $ComponentType (ObjectId=$ObjectId)."
    if ($typeName) { $msg += " solutioncomponentdefinitions.name='$typeName'." }

    if ($StopOnUnknownComponentType) { throw $msg }

    Write-Warning "$msg Defaulting to BARDA12AppSettings. Add an explicit mapping if this isn't desired."
    return 'BARDA12AppSettings'
}

function Get-AddSortWeight([int]$ComponentType) {
    switch ($ComponentType) {
        91 { return 10 }  # Plugin Assembly first
        90 { return 20 }  # Plugin Type next
        92 { return 30 }  # Steps
        93 { return 40 }  # Step Images
        95 { return 50 }  # Service Endpoint
        380 { return 60 } # Env Var Definition
        381 { return 61 } # Env Var Value
        default { return 100 + $ComponentType }
    }
}

Write-Section "7) Add missing components to core solutions"

$missing = $missing | Sort-Object `
    @{ Expression = { Get-AddSortWeight -ComponentType $_.ComponentType } }, `
    @{ Expression = { $_.ComponentType } }, `
    @{ Expression = { $_.ObjectId } }

$addedBySolution = @{}
$addedTotal = 0

foreach ($m in $missing) {
    $ct = [int]$m.ComponentType
    $obj = [string]$m.ObjectId

    $typeName = $null
    if ($componentTypeNameByValue.ContainsKey($ct)) { $typeName = $componentTypeNameByValue[$ct] }

    $targetSolution = Resolve-TargetCoreSolution -ComponentType $ct -ObjectId $obj

    if (-not $coreSolutionIdByName.ContainsKey($targetSolution)) {
        throw "Routing produced target solution '$targetSolution' but it is not in CoreSolutionUniqueNames."
    }

    $label = if ($typeName) { "$ct ($typeName)" } else { "$ct" }
    Write-Host ""
    Write-Host ">> Adding component $obj | type $label --> $targetSolution"

    if ($DryRun) {
        Write-Host "[DRY RUN] Skipping pac add-solution-component."
    } else {
        $baseArgs = @(
            'solution', 'add-solution-component',
            '--solutionUniqueName', $targetSolution,
            '--component', $obj,
            '--componentType', $ct.ToString(),
            '--environment', $EnvironmentUrl
        )

        try {
            Write-Host "##[command]pac $($baseArgs -join ' ')"
            & $pacExe @baseArgs
            if ($LASTEXITCODE -ne 0) { throw "pac exit code $LASTEXITCODE" }
        } catch {
            if ($RetryWithAddRequiredComponents) {
                Write-Warning "Add failed; retrying with --AddRequiredComponents. Error: $($_.Exception.Message)"
                $retryArgs = $baseArgs + '--AddRequiredComponents'
                Write-Host "##[command]pac $($retryArgs -join ' ')"
                & $pacExe @retryArgs
                if ($LASTEXITCODE -ne 0) {
                    throw "Failed to add component $obj (type $ct) to $targetSolution even after retry. pac exit code: $LASTEXITCODE"
                }
            } else {
                throw "Failed to add component $obj (type $ct) to $targetSolution. pac error: $($_.Exception.Message)"
            }
        }
    }

    [void]$coreComponentKeys.Add((New-ComponentKey -ComponentType $ct -ObjectId $obj))

    if (-not $addedBySolution.ContainsKey($targetSolution)) { $addedBySolution[$targetSolution] = 0 }
    $addedBySolution[$targetSolution]++
    $addedTotal++
}

Write-Section "8) Summary"

Write-Host "Sprint solution: $SprintSolutionUniqueName"
Write-Host "Missing components processed: $($missing.Count)"
Write-Host "Components added: $addedTotal"
Write-Host ""

foreach ($k in ($addedBySolution.Keys | Sort-Object)) {
    Write-Host ("- {0}: {1}" -f $k, $addedBySolution[$k])
}

Write-Host ""
Write-Host "Done."