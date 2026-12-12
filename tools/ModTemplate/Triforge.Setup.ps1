# The mod's own copy of Triforge, the one it is built against and Play starts: .triforge\Game in this project.
# Made from the game installed on this computer (asked once in a window; its folder kept in .triforge\engine.txt),
# with only what the game needs to run: no save, no settings, no other mod. Run by Triforge.Mod.targets:
#   -Mode design  Visual Studio opened the project: asks if there is no copy (once: Cancel is not asked again here)
#   -Mode build   a build: asks if there is no copy; copies again when the installed game is newer
#   -Mode update  copies again (dotnet build -t:TriforgeUpdateGame), asking where the game is
# TRIFORGE_DIR (a game's folder) answers without asking. Tests: TF_SETUP_ANSWER (the folder the window would give,
# or "cancel"); TF_SETUP_STEPS ("type=TEXT;ok;browse-init": what a player does in the window, in order) then
# TF_SETUP_SHOT (a picture of the window, then it closes); TF_SETUP_LOG (a file: the window's result and errors).
param([Parameter(Mandatory)][string]$Project, [string]$Mode = "build")

$ErrorActionPreference = "Stop"
$state = Join-Path $Project ".triforge"
$game = Join-Path $state "Game"
$engineFile = Join-Path $state "engine.txt"
$skipped = Join-Path $state "setup-skipped"

# A game's folder (Triforge.exe and the API beside it); anything else - empty, not a path, a file - is not one.
function Test-Engine([string]$dir) {
    if ([string]::IsNullOrWhiteSpace($dir)) { return $false }
    try {
        return (Test-Path -LiteralPath (Join-Path $dir "Triforge.exe") -PathType Leaf) -and
               (Test-Path -LiteralPath (Join-Path $dir "Triforge.Api.dll") -PathType Leaf)
    }
    catch { return $false }
}

# What was typed or picked, as a game's folder: a folder, or Triforge.exe itself; quotes and spaces taken away.
function Folder-Of([string]$text) {
    if ([string]::IsNullOrWhiteSpace($text)) { return "" }
    $p = $text.Trim().Trim('"').Trim()
    try { if ($p -match '\.exe$' -and (Test-Path -LiteralPath $p -PathType Leaf)) { $p = Split-Path -LiteralPath $p } } catch { }
    return $p
}
function Same([string]$a, [string]$b) {
    return $a -and $b -and ([IO.Path]::GetFullPath($a).TrimEnd('\') -ieq [IO.Path]::GetFullPath($b).TrimEnd('\'))
}

function Copy-Game([string]$from) {
    Write-Host "Triforge setup: copying what the game needs from $from to $game"
    New-Item -ItemType Directory -Force $game | Out-Null
    # the program, its libraries (the .NET runtime's too, for a self-contained game), its settings of .NET, the
    # libraries' comments (Visual Studio's help) and symbols, then its folders (the game's data is in Assets);
    # never settings.json, saves, Mods
    & robocopy $from $game *.exe *.dll *.json *.pdb *.xml *.txt /XF settings.json panel.json /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "copy failed ($LASTEXITCODE)" }
    # a library the game no longer has (Triforge.Modding: merged into Triforge.Api)
    Remove-Item -Path (Join-Path $game "Triforge.Modding.*") -Force -ErrorAction SilentlyContinue
    foreach ($d in "Assets", "Branding", "Content", "DevPanel") {
        if (Test-Path -LiteralPath (Join-Path $from $d)) {
            & robocopy (Join-Path $from $d) (Join-Path $game $d) /E /XF panel.json panel_test_errors.txt /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "copy of $d failed ($LASTEXITCODE)" }
        }
    }
    # the native libraries: Windows' only
    foreach ($r in Get-ChildItem (Join-Path $from "runtimes") -Directory -Filter "win*" -ErrorAction SilentlyContinue) {
        & robocopy $r.FullName (Join-Path $game "runtimes\$($r.Name)") /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "copy of runtimes\$($r.Name) failed ($LASTEXITCODE)" }
    }
    Set-Content $engineFile ([IO.Path]::GetFullPath($from))
    Remove-Item $skipped -ErrorAction SilentlyContinue
    $mb = [math]::Round(((Get-ChildItem $game -Recurse -File | Measure-Object Length -Sum).Sum) / 1MB, 1)
    Write-Host "Triforge setup: done ($mb MB in .triforge\Game)."
}

# The window: where the game is. Returns the folder, or $null (Cancel).
function Ask-Folder([string]$known) {
    if ($env:TF_SETUP_ANSWER) {
        if ($env:TF_SETUP_ANSWER -eq "cancel") { return $null }
        if (Test-Engine $env:TF_SETUP_ANSWER) { return $env:TF_SETUP_ANSWER } else { throw "TF_SETUP_ANSWER: no Triforge there" }
    }
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    [Windows.Forms.Application]::EnableVisualStyles()
    $bg = [Drawing.Color]::FromArgb(14, 11, 30); $panel = [Drawing.Color]::FromArgb(32, 22, 54)
    $gold = [Drawing.Color]::FromArgb(240, 196, 92); $text = [Drawing.Color]::FromArgb(230, 228, 240)
    $dim = [Drawing.Color]::FromArgb(150, 146, 170); $bad = [Drawing.Color]::FromArgb(240, 90, 90)
    $line = [Drawing.Color]::FromArgb(70, 58, 100)

    $f = New-Object Windows.Forms.Form
    $f.Text = "Triforge mod: where is the game?"
    $f.ClientSize = New-Object Drawing.Size(620, 330)
    $f.StartPosition = "CenterScreen"; $f.FormBorderStyle = "FixedDialog"; $f.MaximizeBox = $false; $f.MinimizeBox = $false
    $f.TopMost = $true; $f.BackColor = $bg; $f.ForeColor = $text; $f.Font = New-Object Drawing.Font("Segoe UI", 10)
    $logoPath = Join-Path $PSScriptRoot "Triforge.Setup.png"
    if (Test-Path -LiteralPath $logoPath) {
        $logo = New-Object Windows.Forms.PictureBox
        $logo.Image = [Drawing.Image]::FromFile($logoPath); $logo.SizeMode = "AutoSize"; $logo.Location = New-Object Drawing.Point(24, 18)
        $f.Controls.Add($logo)
    }
    $bar = New-Object Windows.Forms.Panel
    $bar.BackColor = $gold; $bar.Location = New-Object Drawing.Point(0, 96); $bar.Size = New-Object Drawing.Size(620, 2)
    $f.Controls.Add($bar)

    $title = New-Object Windows.Forms.Label
    $title.Text = "Where is Triforge on this computer?"; $title.ForeColor = $gold
    $title.Font = New-Object Drawing.Font("Segoe UI Semibold", 13); $title.AutoSize = $true; $title.Location = New-Object Drawing.Point(22, 112)
    $f.Controls.Add($title)

    $about = New-Object Windows.Forms.Label
    $about.Text = "This mod is tried in its own copy of the game, made once from the Triforge installed here. Choose its folder (the one with Triforge.exe): only what the game needs to run is copied into this project's .triforge\Game folder - no save, no settings, no other mod."
    $about.ForeColor = $dim; $about.Location = New-Object Drawing.Point(24, 146); $about.Size = New-Object Drawing.Size(572, 64)
    $f.Controls.Add($about)

    $box = New-Object Windows.Forms.TextBox
    $box.Location = New-Object Drawing.Point(24, 218); $box.Size = New-Object Drawing.Size(468, 28)
    $box.BackColor = $panel; $box.ForeColor = $text; $box.BorderStyle = "FixedSingle"
    $box.Text = $known   # the folder chosen before, if any
    $f.Controls.Add($box)

    function New-Button([string]$label, [int]$x, [int]$y, [int]$w, [bool]$main) {
        $b = New-Object Windows.Forms.Button
        $b.Text = $label; $b.Location = New-Object Drawing.Point($x, $y); $b.Size = New-Object Drawing.Size($w, 32)
        $b.FlatStyle = "Flat"; $b.FlatAppearance.BorderColor = if ($main) { $gold } else { $line }
        $b.BackColor = if ($main) { [Drawing.Color]::FromArgb(60, 48, 30) } else { $panel }
        $b.ForeColor = if ($main) { $gold } else { $text }
        $f.Controls.Add($b)
        return $b
    }
    $browse = New-Button "Browse..." 500 216 96 $false
    $err = New-Object Windows.Forms.Label
    $err.ForeColor = $bad; $err.AutoSize = $true; $err.Location = New-Object Drawing.Point(22, 252)
    $f.Controls.Add($err)
    $ok = New-Button "Copy the game" 352 282 136 $true
    $cancel = New-Button "Cancel" 496 282 100 $false
    $f.AcceptButton = $ok; $f.CancelButton = $cancel

    # Every button runs safe: a problem shows in red in the window, never an error box.
    function Safe([scriptblock]$action) {
        try { & $action }
        catch {
            $err.Text = "Something went wrong: " + $_.Exception.Message
            if ($env:TF_SETUP_LOG) { Add-Content -LiteralPath $env:TF_SETUP_LOG ("error: " + $_.Exception.Message) }
        }
    }
    # Windows' file picker on Triforge.exe itself (Windows PowerShell's folder picker is the old tree)
    $picker = {
        param([bool]$show)
        $d = New-Object Windows.Forms.OpenFileDialog
        $d.Title = "Choose Triforge.exe"; $d.Filter = "Triforge (Triforge.exe)|Triforge.exe|Programs (*.exe)|*.exe"
        $d.CheckFileExists = $true
        $start = Folder-Of $box.Text
        $isDir = $false
        if ($start) { try { $isDir = Test-Path -LiteralPath $start -PathType Container } catch { } }
        if ($isDir) { $d.InitialDirectory = $start }
        if ($show -and $d.ShowDialog($f) -eq "OK") { $box.Text = Split-Path -LiteralPath $d.FileName; $err.Text = "" }
    }
    $choose = {
        $dir = Folder-Of $box.Text
        if (Test-Engine $dir) { $f.Tag = [IO.Path]::GetFullPath($dir); $f.Close() }
        elseif (-not $dir) { $err.Text = "Choose the game's folder first (Browse...)." }
        else { $err.Text = "No Triforge.exe (with Triforge.Api.dll) in this folder." }
    }
    $browse.Add_Click({ Safe { & $picker $true } })
    $ok.Add_Click({ Safe $choose })
    $cancel.Add_Click({ Safe { $f.Close() } })
    if ($env:TF_SETUP_STEPS -or $env:TF_SETUP_SHOT) {
        $f.Add_Shown({
            foreach ($s in ($env:TF_SETUP_STEPS -split ';' | Where-Object { $_ })) {
                if ($s -like "type=*") { $box.Text = $s.Substring(5) }
                elseif ($s -eq "ok") { Safe $choose }
                elseif ($s -eq "browse-init") { Safe { & $picker $false } }   # all but the picker's own window
                if ($f.IsDisposed -or -not $f.Visible) { return }
            }
            if ($env:TF_SETUP_SHOT) {
                $f.Refresh()
                $bmp = New-Object Drawing.Bitmap($f.Width, $f.Height)
                $f.DrawToBitmap($bmp, (New-Object Drawing.Rectangle(0, 0, $f.Width, $f.Height)))
                $bmp.Save($env:TF_SETUP_SHOT, [Drawing.Imaging.ImageFormat]::Png)
            }
            $f.Close()
        })
    }
    [void]$f.ShowDialog()
    if ($env:TF_SETUP_LOG) { Add-Content -LiteralPath $env:TF_SETUP_LOG ("result: " + $f.Tag + " | message: " + $err.Text) }
    return $f.Tag
}

# One setup at a time for this project (Visual Studio may build it twice at once)
$hash = [BitConverter]::ToString([Security.Cryptography.SHA1]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($Project.ToLowerInvariant()))).Replace("-", "").Substring(0, 16)
$mutex = New-Object Threading.Mutex($false, "Triforge.Setup.$hash")
[void]$mutex.WaitOne()
try {
    $have = Test-Engine $game
    $known = if (Test-Path -LiteralPath $engineFile) { (Get-Content -LiteralPath $engineFile -Raw).Trim() } else { "" }
    $source = $null
    if ((Test-Engine $env:TRIFORGE_DIR) -and -not (Same $env:TRIFORGE_DIR $game)) { $source = $env:TRIFORGE_DIR }
    elseif ((Test-Engine $known) -and $Mode -ne "update") { $source = $known }

    if ($have -and $Mode -ne "update") {
        # a build: the installed game changed since the copy -> copied again
        if ($Mode -ne "build" -or -not $source) { exit 0 }
        $src = Get-Item (Join-Path $source "Triforge.Api.dll"); $dst = Get-Item (Join-Path $game "Triforge.Api.dll")
        if ($src.LastWriteTimeUtc -le $dst.LastWriteTimeUtc) { exit 0 }
        try { [IO.File]::Open((Join-Path $game "Triforge.exe"), "Open", "ReadWrite", "None").Dispose() }
        catch { Write-Host "Triforge setup: the installed game is newer, but this copy runs now: it is copied at the next build."; exit 0 }
        Write-Host "Triforge setup: the installed game is newer than this copy."
    }
    elseif (-not $source) {
        if ($Mode -eq "design" -and (Test-Path -LiteralPath $skipped)) { exit 0 }
        $source = Ask-Folder $known
        if (-not $source) {
            New-Item -ItemType Directory -Force $state | Out-Null
            Set-Content $skipped "Cancel was chosen: asked again at the next build."
            Write-Host "Triforge setup: no game chosen. Build again to choose it."
            exit 0   # the build says it (TriforgeCheckGame); Visual Studio does not ask again on its own
        }
    }
    Copy-Game $source
}
finally { $mutex.ReleaseMutex() }
exit 0
