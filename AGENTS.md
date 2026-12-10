# DuckbillDock 작업 지침

한국 FFXIV용 사용자 구성 단축바 플러그인. InternalName/AssemblyName은 DuckbillDock.
시작할 때 `git status`와 `docs/STATUS.md`를 확인한다. 변경 이유와 결과는 한국어로 설명한다.

- 사용자 파일 `tmp_note.md`는 읽기·검색·수정·스테이징하지 않는다.
- 현재 소스 저장소는 https://github.com/PlatyDuckbill/DuckbillDock 이다. 다른 Duckbill 저장소는 참고만 하며 변경하지 않는다.
- 이 초기 작업은 골격만 준비했다. 실제 개발은 `docs/RESUME.md`와 `docs/PRODUCT.md`에서 이어간다.
- Core는 Dalamud/Lumina/ImGui/게임 프로세스에 의존하지 않는다. 게임 접근·실행·UI는 Plugin에 둔다.
- 각 바/신규 기능은 기본 비활성이다. 로그아웃·캐릭터/지역 전환·해제 시 이전 세션의 호버/대기 실행 상태를 비운다.
- 종료/초기화 실패 시 등록한 이벤트·명령을 모두 해제한다. 타인의 명령 핸들러를 제거하지 않는다.
- 공개 Dalamud API를 우선한다. 전역 게임 SHA/DLL MVID·해시 가드를 두지 않는다. 고정 RVA/오프셋과 글로벌 시그니처의 KR 무검증 적용을 금지한다.
- 서버 채팅은 보내지 않는다. 명령 실행기/매크로는 아직 없으며, 구현 전 서버 채팅·우회 실행 차단 계약을 설계한다.
- Draw에서 게임 객체/시트 전체 탐색이나 파일 읽기를 하지 않는다. 게임 자료는 Framework에서 관리 값으로 복사한다.
- 읽지 못한 값은 Unknown이다. 0·미등록·실행 가능으로 추정하지 않는다.
- 지원하지 않는 설정 스키마는 덮어쓰지 않는다. 마이그레이션에는 명시적인 경로와 근거가 필요하다.
- SDK/API는 `global.json`, csproj, lock 파일과 `build/dalamud-reference.json`을 따른다. 변경에는 별도 근거가 필요하다.
- 일반 검증은 `scripts/build.ps1`의 잠금 복원·빌드·실제 DLL 자료/참조·매니페스트·아이콘 검사다. 수동 빌드 후에도 GameDataProbe resources를 수행한다.
- 자동 테스트는 사용자 명시 요청 시에만 추가/실행한다. 빌드·오프라인 검사·인게임 확인·공개 배포를 구분한다.
- 외부 코드/참고 자료의 URL·고정 revision·라이선스·가공 내역을 기록한다. 아이콘 확정본/생성 프롬프트는 assets에 보존한다.
- 완료한 파일만 명시적으로 스테이징/커밋한다. 캐시·자격 증명·SDK/게임 DLL·빌드 산출물을 커밋하지 않는다.
- 공식 Dalamud 저장소에 등록하지 않는다. Release/공용 설치 JSON 갱신은 별도 배포 요청으로 진행한다.
