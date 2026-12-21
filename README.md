<p align="center"><img src="assets/ClickCapture_256.png" width="128" alt="ClickCapture 아이콘"></p>

# ClickCapture

단축키를 누르고 **두 번 클릭**(또는 드래그)하면 그 영역을 캡처해 **클립보드**에 바로 복사하고, **빨간펜**으로 화면 위에 바로 그릴 수 있는 Windows 트레이 앱입니다.

## 기능
- **전역 단축키**(기본값 `Win+S`): 다른 프로그램을 쓰는 중에도 캡처 모드가 시작됩니다
- **클릭 1 → 클릭 2**로 영역을 정합니다. 버튼을 누른 채 드래그해도 됩니다
- 캡처가 끝나면 이미지가 **바로 클립보드에 복사**되므로 `Ctrl+V`로 붙여넣으면 됩니다
- 우클릭: 영역 다시 선택 · `Esc`: 취소
- 여러 모니터와 고해상도(배율 조정) 화면을 지원하며, 실제 픽셀 그대로 캡처합니다

## 즉석 빨간펜(기본값 `Win+B`)
화면을 멈추고 그 위에 마우스로 바로 그립니다. 같은 단축키를 다시 누르면 끝납니다.

| 조작 | 기능 |
|---|---|
| 왼쪽 드래그 | 그리기 (`Shift`를 누른 채 시작하면 직선) |
| `1`~`5` | 빨강 · 파랑 · 초록 · 형광펜 · 검정 |
| 휠 / `+` `-` | 굵기 |
| `Ctrl+Z` / `E` | 되돌리기 / 모두 지우기 |
| `Enter` 또는 캡처 단축키 | 그린 화면에서 클릭 → 클릭으로 영역을 골라 클립보드에 복사 |
| `Esc` / 우클릭 | 끝내기 |

## 트레이 메뉴(우클릭)
| 항목 | 설명 |
|---|---|
| 지금 캡처 | 단축키 없이 캡처 시작(트레이 아이콘 왼쪽 클릭도 같음) |
| 단축키 변경 | Ctrl/Alt/Shift/Win 조합과 키 선택. 쓸 수 없는 조합은 막고, Windows 기능을 덮어쓰는 조합은 경고합니다 |
| 캡처 후 자동 붙여넣기 | 캡처 직전에 쓰던 창에 `Ctrl+V`를 보냅니다 |
| PNG 파일로도 저장 | `사진\ClickCapture\Capture_날짜_시간.png`로 저장 |
| 복사 완료 알림 표시 | 복사 후 알림 표시 |
| Windows 시작 시 자동 실행 | `HKCU\...\Run`에 등록 |
| 저장 폴더 열기 | `사진\ClickCapture` 폴더 열기 |
| 사용법 / 버전 정보 | 현재 단축키가 반영된 사용법, 버전·개발자 정보 |

설정은 `%APPDATA%\ClickCapture\settings.ini`에 저장됩니다.

## 설치
[Releases](../../releases)에서 `ClickCapture.exe`를 내려받아 실행하세요. 설치할 필요 없이, Windows 10/11에 기본으로 들어 있는 .NET Framework 4.x로 실행됩니다.

## 빌드
Windows에 포함된 C# 컴파일러를 쓰므로 따로 설치할 것이 없습니다.

```powershell
.\build.ps1
```

아이콘을 바꾸려면 `assets\icon_source.webp`를 교체하고 `python assets\make_icon.py`를 먼저 실행하세요(Pillow 필요).

## 참고
- 실행 중에는 `Win+S`가 **Windows 검색 대신 캡처**로 동작합니다. 앱을 종료하면 원래대로 돌아옵니다.
- 관리자 권한으로 실행된 창이 앞에 있으면, Windows 보안 정책 때문에 단축키와 자동 붙여넣기가 동작하지 않습니다. 필요하면 ClickCapture도 관리자 권한으로 실행하세요.
- `Win+L`, `Shift+문자`, 문자 키 단독 같은 조합은 단축키로 지정할 수 없습니다.

## 구조
```
src/
  TrayApp.cs        트레이 아이콘, 메뉴, 캡처 흐름, 클립보드
  PenOverlay.cs     빨간펜(화면 위에 그리기)
  InfoDialogs.cs    사용법·버전 정보 창
  AssemblyInfo.cs   버전(1.1.0)·개발자 정보
  CaptureOverlay.cs 클릭 1 → 클릭 2로 영역을 고르는 전체 화면 오버레이
  KeyboardHook.cs   저수준 키보드 훅(Win+S도 가로챌 수 있음)
  HotkeyRules.cs    단축키 조합을 막거나 경고하는 규칙
  HotkeyDialog.cs   단축키 설정 창
  Settings.cs       설정 저장·불러오기
  Native.cs         Win32 API 선언
assets/             아이콘 원본 이미지, .ico, 생성 스크립트
build.ps1           빌드 스크립트
```

## 개발자
Super4osition
