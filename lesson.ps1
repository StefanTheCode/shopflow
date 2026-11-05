# Jump to the start or end state of any course lesson.
#   ./lesson.ps1 u01          -> start of U01
#   ./lesson.ps1 u01 end      -> finished U01
#   ./lesson.ps1 u01 -KeepDb  -> don't reset the database
# Discards local changes, removes untracked files (not node_modules/bin/obj) and re-creates the
# shopflow database so the API re-seeds it on the next run. Needs `docker compose up -d`.
param(
    [Parameter(Mandatory = $true)][string]$Lesson,
    [ValidateSet("start", "end")][string]$Stage = "start",
    [switch]$KeepDb
)
$branch = "$($Lesson.ToLower())-$Stage"
git checkout -f $branch
if ($LASTEXITCODE -ne 0) { Write-Error "Branch $branch not found"; exit 1 }
git clean -fd -e node_modules -e .next
if (-not $KeepDb) {
    docker compose exec -T postgres psql -U shopflow -d postgres -q -c "DROP DATABASE IF EXISTS shopflow WITH (FORCE);" -c "CREATE DATABASE shopflow;"
    if ($LASTEXITCODE -ne 0) { Write-Warning "Database not reset - is 'docker compose up -d' running?" }
}
Write-Host "Now on $branch. Run: dotnet build; dotnet test   (web: cd web; npm install; npm run dev)" -ForegroundColor Green
