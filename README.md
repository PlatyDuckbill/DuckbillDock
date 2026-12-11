# DuckbillDock · 덕빌 독

<img src="assets/duckbilldock-icon.png" width="192" height="192" alt="빈 단축바를 내려다보는 오리부리">

## 설치

공용 DuckbillRepo에서 제공하는 초기 배포판입니다. Dalamud의 사용자 지정 플러그인 저장소에 다음 주소를 추가하고 **DuckbillDock**을 설치하세요.

```text
https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json
```

기존 DuckbillRepo 주소를 이미 등록했다면 새 주소를 추가하지 않고 목록을 새로고침하세요. 방금 안내했던 Dock 개별 repo.json 주소는 사용하지 않습니다.

[0.1.0.1 배포 안내](docs/RELEASES/0.1.0.1.md) · [GitHub Release](https://github.com/PlatyDuckbill/DuckbillDock/releases/tag/v0.1.0.1)

한국 FFXIV용 고정 격자 단축바. **바 최대 10개, 각 바 최대 12행 × 12열(144칸)**. 새 UX의 인게임 확인은 아직 수행하지 않았습니다.

- **바 설정**: `/dbdock` → 바 이름에서 사용/편집 모드·위치 잠금·격자·크기·표시/숨김을 설정합니다. 바 삭제도 이 화면에서 확인 후 처리합니다.
- **버튼 편집**: 편집 모드에서 빈 칸/버튼을 클릭해 이름·아이콘·명령을 설정합니다. 저장/삭제는 해당 버튼만 변경하며 바 사용/모드는 바꾸지 않습니다.
- **동작 테스트**: 버튼 편집의 실행 설정 탭에서 현재 입력을 저장하지 않고 실제 실행할 수 있습니다. 편집 슬롯 클릭은 실행 대신 설정을 여는 동작입니다. 다른 실행 모드 바는 설정창이 열려 있어도 클릭할 수 있습니다.
- **위치/칸 이동**: 편집 모드에서 바 이름을 끌어 바를 옮기고, 이름 클릭으로 바 설정을 엽니다. 버튼은 빈 칸으로 이동하거나 채워진 칸과 교환합니다. 버튼 편집 초안은 이동한 버튼을 따라갑니다.

바 이름 옆 **편집 종료**로 돌아가도 슬롯의 화면 위치는 유지됩니다. **이 바 사용 / 편집 모드 / 위치 잠금**은 별도 설정이며 새 바는 기본 비활성입니다. 우클릭 메뉴는 바 설정/편집 모드/위치 잠금으로 같습니다. 버튼 삭제는 버튼 편집 화면에서만 합니다.

아이콘은 게임 그림 무한 스크롤 목록 또는 PNG/JPG(최대 8MiB)를 선택합니다. 사용자 이미지는 플러그인 설정 폴더 icons에 복사하고 원본을 수정하지 않습니다. 아이콘과 실행 입력은 독립적입니다. 실행 모드의 빈 칸 숨기기는 버튼 자리를 당기지 않습니다.

행/열은 숫자로, 크기는 슬라이더 또는 숫자로 조절합니다. 표시 방식 옆 **닫힘 지연(ms)**은 직접 입력하며 호버 표시일 때 사용합니다. 칸이 남아 있는 영역으로 격자를 줄이면 먼저 이동/삭제하도록 안내합니다.

실행은 한 줄/여러 줄/게임 저장 매크로 중 선택합니다. 최대 15줄과 지원 명령, /wait 1–60, <wait.초>만 처리하며 미지원/채팅/타 플러그인 명령이 있으면 전체를 차단합니다. [실행 계약](docs/EXECUTION.md)을 확인하세요. 테스트와 일반 실행 모두 실패 중단·세션 취소·재시도 없음을 따릅니다.

경고와 테스트 결과는 **로컬 시스템 메시지**로 기록합니다. 실행 중지는 설정의 중지 버튼 또는 `/dbdock stop`으로 합니다. 중앙 하단 알림 창은 사용하지 않으며 일반 버튼 호버에는 이름만 표시합니다.

설정 스키마 7의 고정 칸/좌표/활성 상태는 보존합니다. 제한 밖/지원하지 않는 설정은 덮어쓰지 않습니다. 빌드·[KR 오프라인 대조](docs/KR-NATIVE.md)와 인게임 성공은 별개이며 [검증 기록](docs/VERIFICATION.md)에 구분합니다.

## 개발

필요 환경: Windows, PowerShell 7, .NET SDK **10.0.402**, Dalamud.NET.Sdk **15.0.0** / API **15**. 컴파일 전용 KR 참조는 `build/dalamud-reference.json`으로 고정합니다.

```powershell
pwsh -File scripts/build.ps1
pwsh -File scripts/build.ps1 -Configuration Release
```

스크립트는 최초 실행에 고정 참조 묶음을 `.cache`에 내려받아 검증합니다. 게임/런처 설치를 변경하지 않습니다. 잠금 파일 복원 뒤 빌드하고, 실제 DLL의 참조·한영 내장 자료·매니페스트·출력 아이콘을 확인합니다. 빌드 검사는 인게임 호환성을 증명하지 않습니다.

개발 DLL: `src/DuckbillDock.Plugin/bin/Debug/DuckbillDock.dll`. Dalamud 개발 플러그인으로 수동 등록하며 기존 게임 설정에 자동 설치하지 않습니다.

- [현재 상태](docs/STATUS.md)
- [다음 작업의 시작점](docs/RESUME.md)
- [합의한 기능 범위](docs/PRODUCT.md)
- [호환성 근거](docs/COMPATIBILITY.md)
- [검증 기록](docs/VERIFICATION.md)
- [코드·디자인 출처](docs/SOURCES.md)

이 저장소는 자체 GitHub Release와 사용자 지정 설치 목록으로 배포합니다. 공식 Dalamud 저장소에는 등록하지 않습니다.
