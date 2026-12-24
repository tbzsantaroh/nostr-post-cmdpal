# WinGet向けEXEインストーラーをビルドする。
# 公式テンプレート (Publish a Command Palette extension to WinGet) を元に作成。
# 前提: .NET 10 SDK と Inno Setup 6 が入っていること。
param(
    [string]$ExtensionName = "NostrPost",
    [string]$Configuration = "Release",
    [string]$Version = "0.1.25.0",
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

dotnet restore $ProjectFile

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
    Set-Content -Path "$publishDir\AppxManifest.xml" -Value $manifest -Encoding UTF8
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

    $setupScript | Out-File -FilePath "$ProjectDir\setup-$Platform.iss" -Encoding UTF8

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
