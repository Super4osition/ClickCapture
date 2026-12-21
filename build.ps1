# ClickCapture 빌드 스크립트 (Windows 기본 .NET Framework 컴파일러 사용, 추가 설치 불필요)
# 아이콘을 바꾸려면 assets\icon_source.webp 를 교체하고 python assets\make_icon.py 를 먼저 실행하세요.
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = $PSScriptRoot
$ico = "$root\assets\ClickCapture.ico"
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:"$root\ClickCapture.exe" `
  /win32icon:"$ico" /resource:"$ico",ClickCapture.ico /resource:"$root\assets\ClickCapture_256.png",ClickCapture.png `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll "$root\src\*.cs"
if ($LASTEXITCODE -eq 0) { Write-Host "빌드 완료: $root\ClickCapture.exe" }
