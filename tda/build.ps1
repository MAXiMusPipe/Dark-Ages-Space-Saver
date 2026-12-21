param([string] $OutputDir = '../dist/tda')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $sdk = dotnet --list-sdks | Select-Object -Last 1
    if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install .NET SDK 8 or later.' }
    $compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Security' |
        ForEach-Object { "/reference:$fx\$_.dll" }
    $null = New-Item -ItemType Directory -Force $OutputDir
    $options = @('/nologo','/nostdlib+','/noconfig','/langversion:10','/platform:x64','/deterministic',
        '/optimize+','/utf8output','/target:winexe','/win32icon:shield.ico','/win32manifest:app.manifest',
        '/resource:index-v1-27066359.txt,index','/resource:mips.bin,mips','/resource:shield.png,logo',
        "/out:$OutputDir/DarkAgesSpaceSaver.exe")
    $art = Get-ChildItem -LiteralPath ../app/Art -File -Filter '*.png' |
        Where-Object BaseName -ne 'ARM1A0' | Sort-Object Name |
        ForEach-Object { "/resource:$($_.FullName),$($_.BaseName)" }
    dotnet $compiler @refs @options @art ../app/Archive.cs ../app/Buttons.cs ../app/Hud.cs StreamIndex.cs Scanner.cs Window.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    Copy-Item QuickStart.txt $OutputDir -Force
} finally {
    Pop-Location
}
