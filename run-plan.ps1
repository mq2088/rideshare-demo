$ErrorActionPreference = "Stop"

$plan = "docs/superpowers/plans/2026-03-17-rideshare-demo.md"
$tools = "Bash(*),Read,Write,Edit,Glob,Grep"
$logDir = "docs/logs"
$totalTasks = 15

# Resume support: pass a starting task number as argument
$startTask = if ($args[0]) { [int]$args[0] } else { 1 }

# Create log directory
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

$timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"

Write-Host "`n===== RIDESHARE DEMO BUILD =====" -ForegroundColor Magenta
Write-Host "Plan:   $plan" -ForegroundColor DarkGray
Write-Host "Tasks:  $startTask to $totalTasks" -ForegroundColor DarkGray
Write-Host "Logs:   $logDir/" -ForegroundColor DarkGray
Write-Host ""

# Expected branch after each task merges back
# Task 1 stays on main; Tasks 2-14 create branches then merge back; Task 15 stays on main
$expectedBranch = @{
    1 = "main"; 2 = "main"; 3 = "main"; 4 = "main"; 5 = "main"
    6 = "main"; 7 = "main"; 8 = "main"; 9 = "main"; 10 = "main"
    11 = "main"; 12 = "main"; 13 = "main"; 14 = "main"; 15 = "main"
}

function Get-GitBranch {
    return (git rev-parse --abbrev-ref HEAD 2>$null)
}

function Test-GitClean {
    $status = git status --porcelain 2>$null
    return [string]::IsNullOrWhiteSpace($status)
}

for ($i = $startTask; $i -le $totalTasks; $i++) {
    $taskStart = Get-Date
    $logFile = "$logDir/${timestamp}_task${i}.log"

    Write-Host "`n===== TASK $i / $totalTasks =====" -ForegroundColor Cyan

    # Pre-flight: check git state before tasks that expect main
    if ($i -gt 1) {
        $branch = Get-GitBranch
        $prevExpected = $expectedBranch[$i - 1]

        if ($branch -ne $prevExpected) {
            Write-Host "  WARNING: Expected branch '$prevExpected' but on '$branch'" -ForegroundColor Yellow
            Write-Host "  Previous task may not have merged back. Attempting recovery..." -ForegroundColor Yellow

            # If we're on a feature branch and main exists, try to merge and switch
            if ($branch -ne "main" -and (git rev-parse --verify main 2>$null)) {
                Write-Host "  Merging '$branch' into main and switching..." -ForegroundColor Yellow
                git checkout main 2>$null
                git merge --no-ff $branch -m "merge: auto-recover from $branch" 2>$null
                if ($LASTEXITCODE -ne 0) {
                    Write-Host "  FATAL: Could not auto-recover. Fix git state and re-run:" -ForegroundColor Red
                    Write-Host "    .\run-plan.ps1 $i" -ForegroundColor White
                    exit 1
                }
                Write-Host "  Recovery successful. Now on main." -ForegroundColor Green
            }
        }

        if (-not (Test-GitClean)) {
            Write-Host "  WARNING: Working tree is dirty. Uncommitted changes from previous task." -ForegroundColor Yellow
            Write-Host "  Staging and committing leftover changes..." -ForegroundColor Yellow
            git add -A 2>$null
            git commit -m "chore: commit leftover changes from task $($i-1)" 2>$null
        }
    }

    # Build the prompt with explicit context about current state
    $branch = Get-GitBranch
    $prompt = @"
You are executing a plan to build a rideshare microservices demo.

CURRENT STATE:
- Working directory: C:/Users/whalebeep/Repos/mq2088/rideshare-demo
- Current git branch: $branch
- You are executing Task $i of $totalTasks

INSTRUCTIONS:
1. Read the plan at '$plan'
2. Execute ONLY Task $i — every step, in order
3. Do NOT skip steps. Do NOT execute any other task.
4. After completing all steps, mark each completed step with [x] in the plan file
5. If a step fails, retry once. If it still fails, mark it with [!] and continue to the next step.
6. After the final step, ensure you are on the branch specified by the plan (usually 'main' after merging).
"@

    # Execute the task
    $output = claude -p $prompt `
        --allowedTools $tools `
        --max-turns 50 `
        --output-format text `
        --verbose 2>&1

    $exitCode = $LASTEXITCODE

    # Log output
    $output | Out-File -FilePath $logFile -Encoding utf8
    Write-Host "  Log: $logFile" -ForegroundColor DarkGray

    # Check exit code
    if ($exitCode -ne 0) {
        Write-Host "  FAILED (exit code $exitCode)" -ForegroundColor Red
        Write-Host "  Review the log and fix the issue, then resume with:" -ForegroundColor Yellow
        Write-Host "    .\run-plan.ps1 $i" -ForegroundColor White
        exit 1
    }

    # Post-flight: verify the task actually produced changes
    $elapsed = (Get-Date) - $taskStart
    $elapsedStr = "{0:mm\:ss}" -f $elapsed

    # Check if the plan file was updated (steps marked [x])
    $planContent = Get-Content $plan -Raw
    $taskHeader = "## Task ${i}:"
    $taskSection = ($planContent -split "## Task ")[($i + 0)]
    if ($taskSection -and $taskSection -notmatch '\[x\]') {
        Write-Host "  WARNING: No steps marked [x] — task may not have completed" -ForegroundColor Yellow
    }

    Write-Host "  DONE ($elapsedStr)" -ForegroundColor Green
}

Write-Host "`n===== ALL $totalTasks TASKS COMPLETE =====" -ForegroundColor Magenta
Write-Host "Logs are in $logDir/" -ForegroundColor DarkGray
