param([Parameter(Mandatory=$true)][string]$PackageDirectory,[Parameter(Mandatory=$true)][string]$SdkConfig,[int[]]$AdMajors=@(),[string]$PreviousPackage)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent;$run=Join-Path $root ('.artifacts/installer-matrix-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $run|Out-Null
function Copy-InstallerFixture($sourcePackage, $fixture) {
Copy-Item -LiteralPath $sourcePackage -Destination $fixture -Recurse
$common=Join-Path $fixture 'Installer.Common.ps1'
# Fixture-only mocks: no real AD install, process, account or elevation is changed.
Add-Content -LiteralPath $common -Encoding UTF8 -Value "`nfunction Test-LibrarySearchAdmin { return `$true }`nfunction Get-Process { param([string]`$Name) if(`$Name -ne 'X2'){throw 'Unexpected lookup'} }"
$sum=Join-Path $fixture 'SHA256SUMS.json';$entries=Get-Content -Raw -Encoding UTF8 -LiteralPath $sum|ConvertFrom-Json
foreach($entry in $entries){if($entry.Path -eq 'Installer.Common.ps1'){$entry.SHA256=(Get-FileHash -LiteralPath $common).Hash}}
$entries|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $sum -Encoding UTF8
}
$fixture=Join-Path $run 'package'
Copy-InstallerFixture $PackageDirectory $fixture
. (Join-Path $fixture 'Installer.Common.ps1')
if($PreviousPackage){
 $previousFixture=Join-Path $run 'previous'
 Copy-InstallerFixture $PreviousPackage $previousFixture
 $previousManifest=Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $previousFixture 'hosts/targets.json')|ConvertFrom-Json
}
$configPath=[IO.Path]::GetFullPath($SdkConfig);$configRoot=Split-Path $configPath -Parent
$config=Get-Content -Raw -Encoding UTF8 -LiteralPath $configPath|ConvertFrom-Json
$manifest=Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $fixture 'hosts/targets.json')|ConvertFrom-Json
$passed=0
foreach($sdk in $config.Targets){
 if($AdMajors.Count -gt 0 -and [int]$sdk.AdMajor -notin $AdMajors){continue}
 $source=if([IO.Path]::IsPathRooted($sdk.System)){$sdk.System}else{Join-Path $configRoot $sdk.System};$source=[IO.Path]::GetFullPath($source)
 $info=Get-LibrarySearchAdInfo $source -AllowSdkSnapshot
 $major=[int]$sdk.AdMajor
 if($info.AdMajor -ne $major){throw 'SDK configuration does not match the installed AD major'}
 $hostTarget=@($manifest.Targets|Where-Object {$_.AdMajor -eq $major -and (Get-LibrarySearchHostRuntime $_) -eq $info.ManagedRuntime})
 if($hostTarget.Count -ne 1){throw ('Missing exact target for AD'+$major+' / '+$info.ManagedRuntime)}
 $hostTarget=$hostTarget[0]
 $suffix=Get-LibrarySearchHostSuffix $major $info.ManagedRuntime
 $target=Join-Path $run ($suffix+'/System');New-Item -ItemType Directory -Force -Path $target|Out-Null
 Copy-Item -LiteralPath (Join-Path (Split-Path $source -Parent) 'X2.exe') -Destination (Split-Path $target -Parent)
 foreach($dll in @('Altium.Dxp.Classes.dll','Altium.Dxp.Interfaces.dll')){Copy-Item -LiteralPath (Join-Path $source $dll) -Destination $target}
 # Use real launcher bytes. No version override or cloned SDK-origin.json is used.
 $testUpgrade=$PreviousPackage -and ($info.ManagedRuntime -ne 'net10windows' -or @($previousManifest.Targets|Where-Object {$_.AdMajor -eq $major -and (Get-LibrarySearchHostRuntime $_) -eq $info.ManagedRuntime}).Count -eq 1)
 if($testUpgrade){
  & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $previousFixture 'Install.ps1') -AltiumSystem $target
  if($LASTEXITCODE -ne 0){throw "Previous package installation failed for AD$major"}
  $statePath=Join-Path $target 'LibrarySearchBeta/install-state.json'
  $previousState=Get-Content -Raw -LiteralPath $statePath | ConvertFrom-Json
  $rollbackHashes=@{}
  foreach($relative in @('LibrarySearch.ins','LibrarySearchBeta/install-state.json',$previousState.HostDll,$previousState.CoreDll)){
   $rollbackHashes[$relative]=(Get-FileHash -LiteralPath (Join-Path $target $relative)).Hash
  }
 }
 & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $fixture 'Install.ps1') -AltiumSystem $target -CheckOnly
 if($LASTEXITCODE -ne 0){throw ('AD'+$major+' detection/preflight failed')}
 & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $fixture 'Install.ps1') -AltiumSystem $target
 if($LASTEXITCODE -ne 0){throw ('AD'+$major+' installation fixture failed')}
 $state=Get-Content -Raw -LiteralPath (Join-Path $target 'LibrarySearchBeta/install-state.json')|ConvertFrom-Json
 if($state.Version -ne $manifest.PluginVersion){throw 'Installed version does not match the release manifest'}
 $reg=Get-Content -Raw -LiteralPath (Join-Path $target 'LibrarySearch.ins')
 if($state.AdMajor -ne $major -or $reg -notmatch ([regex]::Escape($state.HostDll)) -or $state.HostDll -cne [IO.Path]::GetFileName($hostTarget.Dll)){throw 'Wrong version registered'}
 $expectedHosts=@($state.HostDll)
 if($testUpgrade){$expectedHosts+=$previousState.HostDll}
 $actualHosts=@(Get-ChildItem -LiteralPath $target -Filter 'LibrarySearch-*-AD*.dll' -File | ForEach-Object Name)
 if((($actualHosts|Sort-Object -Unique) -join ',') -cne (($expectedHosts|Sort-Object -Unique) -join ',')){throw 'Unexpected host DLL deployed'}
 $expectedCore=if($hostTarget.CorePath){$hostTarget.CorePath}else{$manifest.CorePath}
 if($state.CoreDll -cne [IO.Path]::GetFileName($expectedCore) -or (Get-FileHash -LiteralPath (Join-Path $target $state.CoreDll)).Hash -ne $hostTarget.CoreSHA256){throw 'Wrong runtime core deployed'}
 $expectedCores=@($state.CoreDll)
 if($testUpgrade){$expectedCores+=$previousState.CoreDll}
 $actualCores=@(Get-ChildItem -LiteralPath $target -Filter 'LibrarySearch.Core-*.dll' -File | ForEach-Object Name)
 if((($actualCores|Sort-Object -Unique) -join ',') -cne (($expectedCores|Sort-Object -Unique) -join ',')){throw 'Unexpected runtime core deployed'}
 if((Get-FileHash -LiteralPath (Join-Path $target $state.HostDll)).Hash -ne $hostTarget.DllSHA256){throw 'Host hash changed'}
 if(Get-Item -LiteralPath (Join-Path $target $state.HostDll) -Stream Zone.Identifier -ErrorAction SilentlyContinue){throw 'Download marker remains'}
 & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $fixture 'Uninstall.ps1') -AltiumSystem $target
 if($LASTEXITCODE -ne 0){throw 'Uninstall fixture failed'}
 if($testUpgrade){
  foreach($item in $rollbackHashes.GetEnumerator()){
   if((Get-FileHash -LiteralPath (Join-Path $target $item.Key)).Hash -ne $item.Value){throw "Rollback changed $($item.Key)"}
  }
  Write-Host "PASS: AD$major upgraded from $($previousState.Version) to $($state.Version) and restored previous registration, state, host and core"
 }elseif(Test-Path -LiteralPath (Join-Path $target 'LibrarySearch.ins')){throw 'Uninstall fixture retained a new registration'}
 $passed++;Write-Host ('PASS: AD'+$major+' / '+$info.ManagedRuntime+' executable detection, matching host install, hash and uninstall')
}
Write-Host ('RESULT: '+$passed+' SDK targets passed isolated installer integration. Actual AD runtime acceptance remains pending.')
