$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $finder = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $tools = & $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'VC\Tools\MSVC\*\bin\Hostx64\x64\ml64.exe' |
        Sort-Object -Descending | Select-Object -First 1
    if (!$tools) { throw 'Установите инструменты MSVC x64 в Visual Studio Installer.' }
    $linker = Join-Path (Split-Path $tools) 'link.exe'
    dotnet build console/Console.csproj -c Debug
    if ($LASTEXITCODE) { throw 'Ошибка сборки консоли.' }
    $out = 'console/bin/Debug/net10.0'
    & $tools /nologo /c "/Fo$out/position.obj" asm/position.asm
    if ($LASTEXITCODE) { throw 'Ошибка MASM.' }
    & $linker /nologo /dll /noentry /machine:x64 /export:position "/out:$out/position.dll" "$out/position.obj"
    if ($LASTEXITCODE) { throw 'Ошибка компоновки.' }
    dotnet "$out/Console.dll" --asm
    if ($LASTEXITCODE) { throw 'Проверка ASM не пройдена.' }
}
finally { Pop-Location }
