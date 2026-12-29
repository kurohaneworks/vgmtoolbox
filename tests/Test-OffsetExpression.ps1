# Run with Windows PowerShell matching the target platform after building the GUI.
param([string]$Bin = "$PSScriptRoot\..\VGMToolbox\bin\x86\Release")
$ErrorActionPreference = 'Stop'
$library = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath "$Bin\lib\vgmtutil.dll").Path)
if ($library.GetReferencedAssemblies().Name -match '^(jsutil|Microsoft\.JScript)$') {
    throw 'Unexpected script engine reference'
}

# Expected results from the original .NET Framework evaluator.
$cases = @{
    '' = '0'
    '2+3*4' = '14'
    '(2 + 3) * 4' = '20'
    '12 / 3 / 2' = '2'
    '6 - 3 - 1' = '2'
    '010 + 08' = '16'
    '0x20 + 4' = '36'
    '0XFF & 0xf' = '15'
    '1.25 * 4' = '5'
    '1e3 + .5' = '1000'
    '5 / 2' = '2'
    '7 / 2' = '4'
    '2 * -3 + 9' = '3'
    '1 + 2 << 2' = '12'
    '1 << 33' = '2'
    '(-8 >> 2) + 4' = '2'
    '-1 >>> 0' = '4294967295'
    '~(-4)' = '3'
    '1 | 2 ^ 3 & 4' = '3'
    '13 % 5' = '3'
    '(4294967296 - 1) >>> 0' = '4294967295'
    '(4294967296 - 2) & 0xff' = '254'
    '9007199254740993 + 2' = '9007199254740995'
    '0xFFFFFFFFFFFFFFFF' = '-1'
    '(4294967296 + 1) & 1' = '1'
}
foreach ($entry in $cases.GetEnumerator()) {
    $actual = [VGMToolbox.util.MathUtil]::Evaluate($entry.Key)
    if ($actual -cne $entry.Value) { throw "$($entry.Key) expected $($entry.Value), got $actual" }
}

$invalid = @('-1','1/0','0/0','0x','1e','1++2','1--2','1 2','2**3','(1','1)','()',
             '1<2','2&&3','1;2','Math.floor(3.4)','$V','18446744073709551616',('~' * 1000 + '0'))
foreach ($expression in $invalid) {
    if ($null -ne [VGMToolbox.util.MathUtil]::Evaluate($expression)) {
        throw "Expected rejection of $expression"
    }
}
Write-Output "$($cases.Count + $invalid.Count) expression tests passed"
