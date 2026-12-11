# 호환성 기준

- .NET SDK 10.0.402 / rollForward disabled, Dalamud.NET.Sdk 15.0.0 / API 15 유지. Plugin은 SDK의 net10.0-windows7.0/x64, Core/검사기는 net10.0이다.
- 컴파일 참조는 KR Dalamud 15.0.3.7, ClientStructs 7.57.0.9386 묶음이다. URL/revision/참조 무결성 해시는 build/dalamud-reference.json을 유지했다. SDK/lock/참조 고정은 변경하지 않았다.
- GameDataProbe resources는 실제 DLL의 공유 AssemblyRef를 낮은 KR 묶음과 대조한다. Dalamud/ImGui/Lumina/Excel 외 네이티브 연결 때문에 FFXIVClientStructs와 InteropGenerator.Runtime 참조가 추가됐다. 호스트 DLL은 동봉하지 않는다. Core는 계속 게임/UI와 독립적이다.
- 공개 API를 우선하며 게임 드래그/기술 사용에만 호스트의 ClientStructs 생성 바인딩을 쓴다. 이유와 개별 KR 함수/필드의 실제 디스크 이미지 대조 근거는 [KR-NATIVE.md](KR-NATIVE.md)에 있다. Plugin에 고정 RVA/오프셋/시그니처/훅을 추가하지 않았다.
- 무결성 해시는 컴파일 참조에만 사용한다. 실행 중 전역 게임 SHA·DLL MVID/해시를 비교하는 가드는 없다. 기능마다 주소/인스턴스/종류/자료/상태를 확인하고 Unknown이면 닫는다.
- 현재 설정 스키마는 4다. 알 수 없는 스키마는 정의를 순회하지 않고 읽기 전용 안내만 제공하며 저장/바 렌더링/실행을 차단한다.
- 초기화 실패/Dispose에서는 소유한 이벤트와 성공한 등록의 같은 CommandInfo 객체만 해제한다. 지연 콜백은 disposed를 확인한다. 종료 때 실제 사용자 편집이 남아 있으면 자신의 설정을 저장하고, 드래그/대기 클릭/호버/관리 게임 상태를 비운다.

## 스키마 1/2/3 → 4

스키마 1은 명령 텍스트 저장만 한 골격, 2는 타입별 로컬 UI/지도와 별도 열기 영역, 3은 바 자리 열기를 추가한 버전이다. 4는 Locked, 새 입력 Input, 타입/ID 기반 GameBinding을 추가한다. 이전 개발 빌드가 새 의미를 지우며 저장하지 않도록 버전을 구분한다.

Configuration.MigrateKnownVersion은 정확히 1/2/3만 받는다. 모든 경로에서 기존 ID/배열/이름/위치/아이콘/Command를 보존하고 위치를 잠근다. 버전 1만 이전 정책대로 바/버튼을 끄고 Action=None으로 만든다. 버전 2/3의 활성·직접 동작은 보존한다. 1/2는 별도 열기 영역을 유지하고 3의 바 자리 열기 선택도 보존한다. Input과 Game은 비워서 과거 Command가 실행 동작으로 승격되지 않는다.

변환만 읽고 아무 조작하지 않으면 파일을 저장하지 않는다. 실제 편집/명시적 저장 뒤 자동 저장 정책으로 4를 기록한다. 지원하지 않는 버전 추정/초기화/내리기는 없다. 이전 3 개발 빌드는 4를 읽기 전용 처리한다.

SDK/API/참조를 올릴 때는 별도 근거와 lock 변경, 두 구성의 정규 검사가 필요하다. 빌드·참조 검사·KR 오프라인 바인딩 대조는 실제 인게임 드롭/실행·재로드·다른 KR 배포본 성공과 다르다. 새 기능의 인게임 확인은 아직 수행하지 않았다.
