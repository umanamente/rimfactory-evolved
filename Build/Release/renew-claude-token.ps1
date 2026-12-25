# Makes a new Claude token for the release notes and sends it to the secrets of the repository. Nothing is stored on this computer.
# It needs Claude Code and gh, both signed in. Start it with: powershell -ExecutionPolicy Bypass -File renew-claude-token.ps1
param([string] $Repository = 'umanamente/rimfactory-evolved')
$ErrorActionPreference = 'Stop'

$claude = Get-Command claude -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
if (-not $claude) {
    # The desktop app brings its own copy.
    $claude = Get-ChildItem "$env:APPDATA\Claude\claude-code" -Recurse -Depth 2 -Filter claude.exe -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName
}
if (-not $claude) { throw 'Claude Code was not found.' }
gh auth status --hostname github.com | Out-Null
if ($LASTEXITCODE) { throw 'Sign in with "gh auth login" first.' }

Write-Host 'Step 1. Allow access in the browser. The token then appears in this window.'
& $claude setup-token
Write-Host "`nStep 2. Copy the token above, paste it here and press Enter. It stays hidden."
$token = [Net.NetworkCredential]::new('', (Read-Host 'Token' -AsSecureString)).Password -replace '\s', ''
if ($token -notlike 'sk-ant-oat*') { throw 'This is not a token of "claude setup-token". Nothing was sent.' }

$end = (Get-Date).AddYears(1).ToString('yyyy-MM-dd')
$answer = Read-Host "Step 3. The last day of the token, Enter for $end"
if ($answer) { $end = [datetime]::ParseExact($answer, 'yyyy-MM-dd', [cultureinfo]::InvariantCulture).ToString('yyyy-MM-dd') }

$token | gh secret set CLAUDE_CODE_OAUTH_TOKEN --repo $Repository
if ($LASTEXITCODE) { throw 'GitHub did not accept the token.' }
gh variable set CLAUDE_TOKEN_EXPIRES --repo $Repository --body $end
if ($LASTEXITCODE) { throw "The token was sent, but not its end date. Set the variable CLAUDE_TOKEN_EXPIRES to $end by hand." }
Write-Host "Done. GitHub reminds you two months before $end."
