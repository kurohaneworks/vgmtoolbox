$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$destination = Join-Path $PSScriptRoot 'native-x64'
[IO.Directory]::CreateDirectory($destination) | Out-Null

function Install-Library($url, $hash, $entries) {
    $file = [IO.Path]::GetTempFileName()
    try {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $file
        if ((Get-FileHash $file -Algorithm SHA256).Hash -ne $hash) {
            throw "Unexpected SHA256 for $url. Check the upstream release before updating the hash."
        }
        $zip = [IO.Compression.ZipFile]::OpenRead($file)
        try {
            foreach ($path in $entries) {
                $entry = $zip.GetEntry($path)
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $destination $entry.Name), $true)
            }
        } finally { $zip.Dispose() }
    } finally { Remove-Item -LiteralPath $file }
}

$nuget = 'https://api.nuget.org/v3-flatcontainer'
Install-Library "$nuget/stub.system.data.sqlite.core.netframework/1.0.119/stub.system.data.sqlite.core.netframework.1.0.119.nupkg" F5F86B80729323890DA590A8C7BA7957F04E2735E583D075220D1521745E9F4C @('lib/net40/System.Data.SQLite.dll','build/net40/x64/SQLite.Interop.dll')
Install-Library "$nuget/7z.libs/26.6.0/7z.libs.26.6.0.nupkg" C88633B0030499B23860DA1169C9E37F69D8BFE8E07F95CCE67C40E98E33A601 'bin/x64/7z.dll'
Install-Library 'https://www.un4seen.com/files/bass24.zip' 3A03EC9A33D0F4F9D167660DA51C8BB1432E8977496995455AB137277D69636E 'x64/bass.dll'
Install-Library 'https://www.un4seen.com/files/bassmidi24.zip' 317EC770D71266B5294543D7C87CBBB39ABA38BC8BC623AF518A96C670392234 'x64/bassmidi.dll'
