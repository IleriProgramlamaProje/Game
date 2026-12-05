param([string]$GodotExe,[switch]$ValidateOnly)
$ErrorActionPreference='Stop'
$release=Split-Path -Parent $PSScriptRoot
$meta=Get-Content -LiteralPath (Join-Path $release 'RELEASE.json') -Raw -Encoding utf8 | ConvertFrom-Json
foreach($item in @($meta.dist,$meta.model,$meta.tokenizer)){
    $path=Join-Path $release $item.dosya
    if(-not(Test-Path -LiteralPath $path)){throw ('Eksik LFS dosyası: '+$item.dosya+'. git lfs pull çalıştırın.')}
    if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $item.sha256){throw ('LFS içeriği/özeti eksik veya farklı: '+$item.dosya)}
}
$source=Join-Path $release 'source'
$theme=Join-Path $source 'docs/Docs/tema.json'
if(-not(Test-Path -LiteralPath $theme)){throw 'Ortak tema dosyası eksik.'}
$roles=@((Get-Content -LiteralPath $theme -Raw -Encoding utf8 | ConvertFrom-Json).karakterler.anahtar)
if($roles.Count -ne 23 -or @($roles | Select-Object -Unique).Count -ne 23){throw 'Tema rolleri geçersiz.'}
if((Get-FileHash -LiteralPath $theme).Hash -ne (Get-FileHash -LiteralPath (Join-Path $source 'game/Veri/tema.json')).Hash){throw 'Python ve oyun temaları farklı.'}
if($ValidateOnly){Write-Output 'Doğrulandı: orijinal EXE ZIP, ön eğitimli model, tokenizer ve ortak tema.';exit 0}
if(-not $GodotExe -or -not(Test-Path -LiteralPath $GodotExe)){throw 'Godot 4.7.2 Mono EXE yolunu -GodotExe ile belirtin.'}
$build=Join-Path $release 'build'
if(Test-Path -LiteralPath $build){throw 'build klasörü zaten var. Önceki çıktılar otomatik silinmez; yeni bir temiz checkout kullanın.'}
New-Item -ItemType Directory -Path $build | Out-Null
# Doğrulanmış dağıtım, yerel Python/.NET çalışma zamanları için kaynak olur.
Expand-Archive -LiteralPath (Join-Path $release $meta.dist.dosya) -DestinationPath (Join-Path $build 'donor')
$stage=(Get-ChildItem -LiteralPath (Join-Path $build 'donor') -Directory | Select-Object -First 1).FullName
Copy-Item -LiteralPath (Join-Path $source 'game') -Destination (Join-Path $build 'game') -Recurse
Copy-Item -LiteralPath (Join-Path $source 'global.json') -Destination (Join-Path $build 'global.json')
foreach($item in @($meta.model,$meta.tokenizer)){
    $relative=$item.dosya.Substring('source/'.Length)
    Copy-Item -LiteralPath (Join-Path $release $item.dosya) -Destination (Join-Path $stage $relative) -Force
}
Get-ChildItem -LiteralPath (Join-Path $source 'AI-github/ai') | Where-Object {$_.Name -ne 'testler'} | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $stage 'AI-github/ai') -Recurse -Force
}
Copy-Item -LiteralPath $theme -Destination (Join-Path $stage 'docs/Docs/tema.json') -Force
$previous=[Environment]::GetEnvironmentVariable('UseSharedCompilation','Process')
$previousPythonHome=[Environment]::GetEnvironmentVariable('PYTHONHOME','Process')
$previousNoUser=[Environment]::GetEnvironmentVariable('PYTHONNOUSERSITE','Process')
try{
    $env:UseSharedCompilation='false'
    dotnet publish (Join-Path $PSScriptRoot 'Launcher/Launcher.csproj') -c Release -o $stage -p:NuGetAudit=false
    if($LASTEXITCODE -ne 0){throw 'Başlatıcı derlemesi başarısız.'}
    $target=Join-Path $stage 'runtime/game/BUYRUK.Game.exe'
    $log=Join-Path $build 'export.log'
    $project=Join-Path $build 'game'
    $p=Start-Process -FilePath $GodotExe -WorkingDirectory $build -WindowStyle Hidden -PassThru -Wait -ArgumentList @('--headless','--path',('"'+$project+'"'),'--export-release','"Windows Desktop"',('"'+$target+'"'),'--log-file',('"'+$log+'"'))
    if($p.ExitCode -ne 0 -or (Get-Content -LiteralPath $log | Select-String 'ERROR:')){throw 'Godot dışa aktarımı başarısız; build/export.log dosyasını kontrol edin.'}
    $note='Bu dosyalar kaynaktan yeniden derlendi. Önceki kabul raporu orijinal dist ZIP içindir; bu yeni çıktıda EXE kabul testlerini tekrar yapın.'
    [IO.File]::WriteAllText((Join-Path $stage 'REBUILT_NOT_ACCEPTED.txt'),$note,[Text.UTF8Encoding]::new($false))
    $readme=Join-Path $stage 'README.md'
    [IO.File]::WriteAllText($readme,($note+"`r`n`r`n"+(Get-Content -LiteralPath $readme -Raw -Encoding utf8)),[Text.UTF8Encoding]::new($false))
    $python=Join-Path $stage 'runtime/python/python.exe'
    $env:PYTHONHOME=Join-Path $stage 'runtime/python'
    $env:PYTHONNOUSERSITE='1'
    & $python -B -X utf8 (Join-Path $PSScriptRoot 'package_runtime.py') $stage (Join-Path $build 'BUYRUK-Windows-1.0.1-rebuilt.zip')
    if($LASTEXITCODE -ne 0){throw 'Yeniden paketleme başarısız.'}
}finally{
    [Environment]::SetEnvironmentVariable('UseSharedCompilation',$previous,'Process')
    [Environment]::SetEnvironmentVariable('PYTHONHOME',$previousPythonHome,'Process')
    [Environment]::SetEnvironmentVariable('PYTHONNOUSERSITE',$previousNoUser,'Process')
}
