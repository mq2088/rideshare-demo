$plan = "docs/superpowers/plans/2026-03-17-rideshare-demo.md"
$tools = "Bash(*),Read,Write,Edit,Glob,Grep"

for ($i = 1; $i -le 15; $i++) {
    Write-Host "`n===== TASK $i =====" -ForegroundColor Cyan
    claude -p "Read the plan at $plan. Execute ONLY Task $i. Follow every step exactly. Do not skip steps. Do not execute any other task. Mark completed steps with [x] in the plan file." `
        --allowedTools $tools `
        --max-turns 50 `
        --verbose

    if ($LASTEXITCODE -ne 0) {
        Write-Host "Task $i failed. Stopping." -ForegroundColor Red
        break
    }
    Write-Host "Task $i complete." -ForegroundColor Green
}

Write-Host "`n===== ALL TASKS COMPLETE =====" -ForegroundColor Green
