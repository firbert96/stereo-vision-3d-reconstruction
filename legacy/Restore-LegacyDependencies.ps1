$ErrorActionPreference = 'Stop'
$cache = Join-Path $PSScriptRoot 'obj/compat'
New-Item -ItemType Directory -Path $cache -Force | Out-Null

function Expand-Dependency($Name, $Url) {
    $archive = Join-Path $cache "$Name.zip"
    $destination = Join-Path $cache $Name
    $complete = Join-Path $destination '.complete'
    if (Test-Path $complete) { return $destination }
    $download = "$archive.partial"
    & curl.exe --fail --location --retry 2 --output $download $Url
    if ($LASTEXITCODE -ne 0) { throw "Download failed for $Name." }
    Move-Item -LiteralPath $download -Destination $archive -Force
    Expand-Archive -LiteralPath $archive -DestinationPath $destination -Force
    New-Item -ItemType File -Path $complete -Force | Out-Null
    return $destination
}

$nuget = 'https://api.nuget.org/v3-flatcontainer'
$null = Expand-Dependency 'net48' "$nuget/microsoft.netframework.referenceassemblies.net48/1.0.3/microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg"
$null = Expand-Dependency 'mathnet' "$nuget/mathnet.numerics/4.5.1/mathnet.numerics.4.5.1.nupkg"
$openTkVersion = '1.1.1589.5942'
$openTk = Expand-Dependency 'opentk' "$nuget/opentk/$openTkVersion/opentk.$openTkVersion.nupkg"
$glControl = Expand-Dependency 'opentk-glcontrol' "$nuget/opentk.glcontrol/$openTkVersion/opentk.glcontrol.$openTkVersion.nupkg"
$emgu = Expand-Dependency 'emgu' 'https://downloads.sourceforge.net/project/emgucv/emgucv/3.2/libemgucv-windesktop-3.2.0.2682.zip'

$managed = Join-Path $cache 'managed'
$native = Join-Path $cache 'native-x64'
New-Item -ItemType Directory -Path $managed, $native -Force | Out-Null
foreach ($file in 'bin/Emgu.CV.World.dll', 'bin/Emgu.CV.UI.dll', 'bin/Emgu.CV.UI.GL.dll', 'bin/ZedGraph.dll') {
    Copy-Item -LiteralPath (Join-Path $emgu $file) -Destination $managed -Force
}
Copy-Item -LiteralPath (Join-Path $openTk 'lib/net40/OpenTK.dll') -Destination $managed -Force
Copy-Item -LiteralPath (Join-Path $glControl 'lib/net40/OpenTK.GLControl.dll') -Destination $managed -Force

Get-ChildItem -LiteralPath (Join-Path $emgu 'bin/x64') -Filter '*.dll' -File |
    Copy-Item -Destination $native -Force
Write-Host 'Dependencies ready for the Visual Studio solutions.'
