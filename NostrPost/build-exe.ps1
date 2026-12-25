# WinGet向けEXEインストーラーをビルドする。
# 公式テンプレート (Publish a Command Palette extension to WinGet) を元に作成。
# 前提: .NET 10 SDK と Inno Setup 6 が入っていること。
param(
    [string]$ExtensionName = "NostrPost",
    [string]$Configuration = "Release",
    [string]$Version = "0.1.35.0",
    [string[]]$Platforms = @("x64", "arm64")
)

$ErrorActionPreference = "Stop"

Write-Host "Building $ExtensionName EXE installer..."
Write-Host "Version: $Version"
Write-Host "Platforms: $($Platforms -join ', ')"

$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectFile = "$ProjectDir\$ExtensionName.csproj"

# アイコン生成（原画からPNG/ICOを作る。Pillowが無ければ生成済みファイルを使う）
python "$ProjectDir\..\scripts\generate-assets.py"
if ($LASTEXITCODE -ne 0) {
    throw "generate-assets.py failed with exit code: $LASTEXITCODE"
}

dotnet restore $ProjectFile
if ($LASTEXITCODE -ne 0) {
    throw "dotnet restore failed with exit code: $LASTEXITCODE"
}

foreach ($Platform in $Platforms) {
    Write-Host "`n=== Building $Platform ==="

    dotnet publish $ProjectFile `
        --configuration $Configuration `
        --runtime "win-$Platform" `
        --self-contained true `
        -p:Unpackaged=true `
        -p:Platform=$Platform `
        --output "$ProjectDir\bin\$Configuration\win-$Platform\publish"

    if ($LASTEXITCODE -ne 0) {
        throw "Build failed for $Platform with exit code: $LASTEXITCODE"
    }

    # その場登録用のレイアウトを publish 先へ揃える。
    # コマンドパレットの発見は AppExtensionCatalog 経由のため、AppxManifest.xml と
    # Assets / Public がインストール先に無いと拡張として認識されない。
    $publishDir = "$ProjectDir\bin\$Configuration\win-$Platform\publish"
    $manifest = Get-Content "$ProjectDir\Package.appxmanifest" -Raw
    $manifest = $manifest -replace '\$targetnametoken\$\.exe', "$ExtensionName.exe"
    $manifest = $manifest -replace '\$targetentrypoint\$', 'Windows.FullTrustApplication'
    $manifest = $manifest -replace 'Version="[\d.]+"', "Version=`"$Version`""
    $manifest = $manifest -replace '(<Identity[^>]*?)( ?/>)', "`$1 ProcessorArchitecture=`"$Platform`"`$2"
    $manifest = $manifest -replace '<Resource Language="x-generate"\s*/>', '<Resource Language="ja-JP" />'
    # Set-Content -Encoding UTF8 はBOM付きで書くが、BOM付きAppxManifest.xmlは
    # Add-AppxPackage が「XML宣言の構文が正しくありません」で弾く。
    # 宣言 (encoding="utf-8") と一致するBOMなしUTF-8で明示的に書く。
    # 先頭のBOM・空白を取り除き、XML宣言を正規形へそろえる。
    # (チェックアウト時の改行変換やBOMの有無で宣言の見え方が変わるため、
    #  厳密一致で落とすのではなく正規化してから書く)
    $manifest = $manifest.TrimStart([char]0xFEFF, ' ', "`t", "`r", "`n")
    $manifest = $manifest -replace '^\s*<\?xml[^?]*\?>\s*', "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n"
    if (-not $manifest.StartsWith('<?xml version="1.0" encoding="utf-8"?>')) {
        $manifest = "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n" + $manifest
    }
    $manifestPath = "$publishDir\AppxManifest.xml"
    [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))
    # 生成物を検証する: BOMが無いこと、XMLとしてパースできること
    $manifestBytes = [System.IO.File]::ReadAllBytes($manifestPath)
    if ($manifestBytes.Length -ge 3 -and $manifestBytes[0] -eq 0xEF -and $manifestBytes[1] -eq 0xBB -and $manifestBytes[2] -eq 0xBF) {
        throw "AppxManifest.xml: UTF-8 BOM must not be present"
    }
    try {
        [xml](Get-Content $manifestPath -Raw -Encoding UTF8) | Out-Null
    } catch {
        throw "AppxManifest.xml: XML parse failed: $($_.Exception.Message)"
    }
    # インストール時のその場登録スクリプト。失敗してもログで気づけるよう
    # 結果をインストール先の register.log へ残す。
    $registerScript = @'
$ErrorActionPreference = "Continue"
$logPath = Join-Path $PSScriptRoot "register.log"
"$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Add-AppxPackage -Register AppxManifest.xml" |
    Out-File -FilePath $logPath -Encoding UTF8
try {
    Add-AppxPackage -Register (Join-Path $PSScriptRoot "AppxManifest.xml") -ForceApplicationShutdown -ErrorAction Stop
    "OK" | Out-File -FilePath $logPath -Append -Encoding UTF8
} catch {
    "FAILED: $($_.Exception.Message)" | Out-File -FilePath $logPath -Append -Encoding UTF8
}
'@
    [System.IO.File]::WriteAllText("$publishDir\register.ps1", $registerScript, [System.Text.UTF8Encoding]::new($true))
    New-Item -ItemType Directory -Force -Path "$publishDir\Assets", "$publishDir\Public" | Out-Null
    Copy-Item "$ProjectDir\Assets\*.png" -Destination "$publishDir\Assets" -Force

    $setupTemplate = Get-Content "$ProjectDir\setup-template.iss" -Raw

    $setupScript = $setupTemplate -replace '#define AppVersion ".*"', "#define AppVersion `"$Version`""
    $setupScript = $setupScript -replace 'OutputBaseFilename=(.*?)\{#AppVersion\}', "OutputBaseFilename=`$1{#AppVersion}-$Platform"
    $setupScript = $setupScript -replace 'Source: "bin\\Release\\win-x64\\publish', "Source: `"bin\Release\win-$Platform\publish"

    if ($Platform -eq "arm64") {
        $setupScript = $setupScript -replace '(\[Setup\][^\[]*)(MinVersion=)', "`$1ArchitecturesAllowed=arm64`r`nArchitecturesInstallIn64BitMode=arm64`r`n`$2"
    } else {
        $setupScript = $setupScript -replace '(\[Setup\][^\[]*)(MinVersion=)', "`$1ArchitecturesAllowed=x64compatible`r`nArchitecturesInstallIn64BitMode=x64compatible`r`n`$2"
    }

    # .iss には日本語が含まれる。BOMなしUTF-8だと Inno Setup がANSIとして読み、
    # 文字化けや解析失敗の原因になるため、BOM付きUTF-8で明示的に書く。
    [System.IO.File]::WriteAllText("$ProjectDir\setup-$Platform.iss", $setupScript, [System.Text.UTF8Encoding]::new($true))

    $InnoSetupPath = "${env:ProgramFiles(x86)}\Inno Setup 6\iscc.exe"
    if (-not (Test-Path $InnoSetupPath)) {
        $InnoSetupPath = "${env:ProgramFiles}\Inno Setup 6\iscc.exe"
    }
    if (-not (Test-Path $InnoSetupPath)) {
        throw "Inno Setup not found at expected locations"
    }

    & $InnoSetupPath "$ProjectDir\setup-$Platform.iss"
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup failed for $Platform with exit code: $LASTEXITCODE"
    }

    $installer = Get-ChildItem "$ProjectDir\bin\$Configuration\installer\*-$Platform.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($installer) {
        $sizeMB = [math]::Round($installer.Length / 1MB, 2)
        Write-Host "Created $Platform installer: $($installer.Name) ($sizeMB MB)"
    }
}

Write-Host "`nBuild completed successfully!"
