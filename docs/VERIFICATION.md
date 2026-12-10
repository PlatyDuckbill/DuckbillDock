# 검증 기록

## 2026-12-10 초기 골격

Windows / PowerShell 7 / 설치된 .NET SDK 10.0.402. 첫 의존성 lock 파일 생성 후 아래 정규 빌드의 locked restore가 모두 성공했다. 컴파일 전용 참조를 기본 스크립트로 이 저장소의 `.cache`에 내려받고 고정 ZIP/모듈 해시를 확인했다. 다른 프로젝트의 SDK/게임 설치는 변경하지 않았다.

```powershell
./scripts/build.ps1
./scripts/build.ps1 -Configuration Release
```

Debug/Release 각각 경고 0·오류 0.

| 검사 | 결과 |
| --- | --- |
| 실제 Plugin AssemblyRef | Dalamud 15.0.3.7 / Dalamud.Bindings.ImGui 1.0.0.0, 고정 묶음과 일치 |
| Core 독립성 | 실제 Core DLL에 Dalamud/Lumina/FFXIV/ImGui 참조 없음 |
| 한영 리소스 | enum·원본 resx·실제 DLL/ko 위성 각 9키 일치, 포맷 자리표시자 일치 |
| 매니페스트/어셈블리 | InternalName DuckbillDock / 0.1.0.0 / API 15 / 저장소 URL 일치 |
| 아이콘 | 512×512 RGBA PNG, 출력 images/icon.png가 소스와 SHA256 일치 |
| 산출물 | 자체 DLL/Core/매니페스트/deps/ko 위성/아이콘/고지 존재 |
| 의존성 | 다른 Duckbill 플러그인·KamiToolKit 의존성 없음, 호스트 DLL 미동봉 |
| 축소 이미지 | 128px·64px를 직접 열어 오리부리·4×2 슬롯·금색 선택 테두리 확인 |

초기 구현의 첫 빌드에서는 아직 작성 전이던 `THIRD-PARTY-NOTICES.txt` 복사 단계가 실패했다. 고지 작성 뒤 정규 Debug/Release 전체 검사에 성공했다. SDK/API를 변경하거나 검사를 우회하지 않았다.

정적 확인: 명령 등록 성공분만 추적해 Dispose/초기화 실패 시 해제하고, UI 이벤트 세 종류를 해제한다. 지원하지 않는 설정 버전은 저장 콜백을 차단한다. 현재 게임 객체/시트/프로세스 접근이나 단축 동작 실행 경로는 없다.

위 결과는 빌드와 오프라인 산출물 검사다. 인게임 로드·설정 열기·언어/테마 저장·재로드/해제·다른 KR 배포본에서의 로드는 **미확인**이다. 자동 테스트는 추가/실행하지 않았다. 공개 Release, 공용 설치 목록 갱신, 사용자 게임 환경에 자동 설치는 하지 않았다.
