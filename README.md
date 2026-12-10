# DuckbillDock · 덕빌 독

<img src="assets/duckbilldock-icon.png" width="192" height="192" alt="빈 단축바를 내려다보는 오리부리">

한국 FFXIV용 사용자 구성 단축바 플러그인. **현재는 개발 골격만 있으며 단축바 실행 기능은 아직 없습니다.**

목표는 하위 메뉴를 거치지 않는 직접 실행 버튼과, 평소 숨겨졌다가 마우스를 올리면 나타나는 단축바입니다. 여러 바와 각 버튼의 동작·아이콘·배치를 구성하는 기능은 다음 작업에서 구현합니다. 아이콘의 4×2 배열은 시각 디자인이며 제품의 고정 슬롯 제한은 아닙니다.

현재 골격은 `/dbdock` 또는 `/duckbilldock`으로 여는 설정 화면, 한국어/영어, 스모크/펄 테마, 버전이 있는 설정 저장과 게임에 의존하지 않는 Core 정의를 제공합니다. 명령 실행·호버 감지·게임 훅·서버 채팅 전송은 연결하지 않았습니다.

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

이 저장소는 공개 소스 개발용입니다. 공개 Release와 공용 설치 목록에는 아직 배포하지 않았습니다.
