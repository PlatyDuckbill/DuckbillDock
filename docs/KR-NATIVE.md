# KR 네이티브 경로의 오프라인 대조

2026-12-11. 사용자가 지정한 C:/Program Files (x86)/FINAL FANTASY XIV - KOREA/game/ffxiv_dx11.exe를 읽기 전용으로 분석했다. ffxivgame.ver는 2026.11.25.0000.0000, 파일 크기는 51,886,336바이트였다. 실행 중 게임 메모리를 읽거나 쓰지 않았고 게임 파일/설치를 수정하지 않았다.

## 근거와 범위

고정 KR 참조의 FFXIVClientStructs 7.57.0.9386 PDB SourceLink는 upstream revision d6397a76b3a63c2b247025dc296653182b718ca6을 가리킨다. SourceLink만으로 KR 호환을 가정하지 않고, 실제 KR PE의 실행 섹션에서 해당 함수 식별과 호출 연결/필드 접근을 대조했다. 분석은 .cache/native-audit의 읽기 전용 임시 도구와 Iced 1.21.0으로 수행했다. 자동 테스트나 게임 동작 실행이 아니다.

아래 RVA는 이번 디스크 이미지에서 관찰한 분석 기록이며 플러그인에 들어가는 고정 주소가 아니다. 플러그인은 호스트 생성 바인딩만 사용한다.

| 바인딩 | 단일 식별 / 관찰 대상 |
| --- | --- |
| ActionManager.Instance | 1매치; 싱글턴 자료 RVA 028AB8C0 |
| UseAction | 1매치; 대상 함수 RVA 008EA180 |
| GetActionStatus | 1매치; 대상 함수 RVA 008E6D70, UseAction 내부에서도 같은 함수 호출 |
| GetAdjustedActionId | 1매치; 대상 RVA 008E9AD0, UseAction의 기술 보정 경로와 일치 |
| AtkStage.Instance | 1매치; 전역 포인터 자료 RVA 02AA2CD0 |
| CancelDragDrop | 1매치; 함수 RVA 00642F40; 활성 드래그 확인 후 fly-back 종료 경로로 연결 |
| StartDragDrop / GetSpellIdForAction | 각 1매치; 드래그 소스/플래그와 종류별 기술 매핑을 교차 확인하기 위한 분석 전용 함수 |

드래그 필드 대조: AtkStage의 manager 위치와 IsDragging/DragDrop1/DragDropS/소스 Type/IsActive 접근이 SDK 구조와 맞는다. Start/Cancel과 게임 호출부에서 manager와 인터페이스를 선택하는 흐름을 확인했다. 공유 payload를 반환하는 두 leaf 함수는 stage의 payload 컨테이너 위치를 가리킨다. Plugin에서는 숫자 오프셋을 재작성하지 않고 SDK 필드로 접근한다. 지원하는 소스의 Int2를 후보 ID로 읽되 종류별 KR 시트에서 다시 확인하고, 등록 화면에 이름/아이콘을 표시한다. 인벤토리 슬롯/매크로 등 의미가 다른 Int2는 받지 않는다.

종류별 매핑 대조: Action/Item/GeneralAction/Mount에 해당하는 경로가 존재한다. MainCommand/Companion/CraftAction 등까지 같은 경로로 실행된다고 확장하지 않았다. 그 종류의 아이콘은 차단한다. 재사용/대상/습득/탈것 조건 등은 실제 GetActionStatus로 확인하고 0 이외 또는 읽지 못한 값은 실행 불가다.

## 한계와 인게임 확인

이 대조는 이 설치본의 **정적 바인딩/자료 구조 근거**다. 라이브 호스트의 주소 해석 성공, 게임 자료 로딩, 마우스 입력 소유권/원본 단축바 보존, 실제 기술·아이템·탈것 사용, 다른 KR 배포본/다음 패치의 성공을 증명하지 않는다. 이 항목은 VERIFICATION의 미확인 목록으로 남긴다.

런타임은 기능마다 주소 해석/인스턴스/타입/ID/상태를 확인하고 실패 시 Unknown으로 닫는다. 전역 게임 SHA·DLL 해시/MVID 비교, 고정 RVA 호출, 자체 시그니처 스캔/훅, 자료가 없는 경우 다른 실행기로 우회하는 경로를 추가하지 않았다. 다음 KR 패치에서는 이 근거를 다시 검토해야 한다.

게임 바이너리·역어셈블 원문·추출 아이콘은 소스나 배포물에 넣지 않는다. 외부 API/분석 도구의 revision과 라이선스는 SOURCES.md에 있다.

## 2026-12-11 저장 매크로 읽기 오프라인 대조

동일 KR 실행 파일을 읽기 전용으로 확인했다. 아래 주소는 분석 기록이며 실행 코드에 넣지 않는다.

- RaptureMacroModule.GetMacro 고정 참조 패턴 1매치, RVA 007C97A0. set<2/index<100 검사와 0x688 stride·배열 시작 0x60을 확인했다. 런타임은 자체로 범위를 검사한 후 호스트 바인딩만 호출한다.
- UIModule 매크로 getter 1매치, RVA 00786B80. 자료 주소 RVA 02189C58의 함수 포인터와 vtable slot 12를 대조했다. 인접 slot 11/13의 Log/Hotbar getter와 순서도 확인했다. 런타임 UIModule은 공개 IGameGui.GetUIModule에서 받는다.
- Macro.Clear 분석 전용 1매치, RVA 007C9520. 이름 시작 +8, 줄 시작 +0x70, 줄 stride 0x68, 15회 반복을 확인했다. SetMacroLines 분석 전용 1매치 RVA 007CB280도 같은 줄 시작/stride/15줄 경계를 사용한다. 이 쓰기 함수들은 플러그인에서 호출하지 않는다.
- 이름/본문은 호스트 Utf8String의 크기·길이·포인터를 확인해 Framework에서 관리 문자열로 복사한다. 매크로 실행·수정·저장 함수는 호출하지 않는다. 읽기 실패는 Unknown으로 차단한다.

이 결과는 현재 디스크 이미지의 읽기 경로 근거이며 실제 호스트의 매크로 준비 시점·개인/공유 읽기·번호 선택·실행 성공을 증명하지 않는다. 이후 KR 변경 시 개별 근거를 다시 검토한다. 분석 자료는 git 무시 경로 .cache/native-audit에만 보관한다.