# 출처와 가공 기록

2026-12-10 초기화. 다른 저장소의 파일은 읽기만 했으며 변경하지 않았다.

## 2026-12-11 게임 드래그와 직접 실행

- 고정 KR 참조의 FFXIVClientStructs.pdb SourceLink에서 실제 소스 revision `d6397a76b3a63c2b247025dc296653182b718ca6`을 읽었다. [소스](https://github.com/aers/FFXIVClientStructs/tree/d6397a76b3a63c2b247025dc296653182b718ca6), [MIT 라이선스](https://github.com/aers/FFXIVClientStructs/blob/d6397a76b3a63c2b247025dc296653182b718ca6/LICENSE).
- 조사 경로는 `FFXIVClientStructs/FFXIV/Client/Game/ActionManager.cs`, `Component/GUI/AtkStage.cs`, `AtkDragDropManager.cs`, `AtkDragDropInterface.cs`, `AtkComponentDragDrop.cs`다. 바인딩/종류/인자 계약 확인에 사용했으며 구현을 복사하거나 글로벌 시그니처를 Plugin에 넣지 않았다.
- 사용자가 지정한 KR 게임 파일을 읽기 전용으로 대조했다. 함수 식별/호출 연결/드래그 필드 근거와 한계는 [KR-NATIVE.md](KR-NATIVE.md)에 기록했다. 실제 게임 동작 실행이나 게임 파일/실행 중 메모리 변경은 하지 않았다. 원문 바이너리·역어셈블 출력은 커밋하지 않는다.
- 오프라인 분석 전용 [Iced 1.21.0](https://github.com/icedland/iced/tree/601c40570d6c986c8e1a6a2e483dd2fdf5ade552), revision `601c40570d6c986c8e1a6a2e483dd2fdf5ade552`, MIT. 설치된 NuGet nuspec에서 버전/repository/license를 확인했다. `.cache/native-audit`에서 SDK PEReader와 함께 사용했으며 Plugin 참조/배포 의존성으로 추가하지 않았다. 도구 원본은 수정하지 않았다.
- 자매 저장소에서는 기존 호스트 생성 바인딩 사용 패턴을 읽기만 했다. 이 실행기·파서·드래그 전달·바 직접 편집 구현은 이 저장소에서 작성했다. 다른 Duckbill DLL·QoLBar 코드나 다른 저장소의 실행기를 가져오지 않았다. 대표 아이콘은 변경하지 않았다.

## 첫 단축바 구현의 API 조사

2026-12-10 열람. 편집기/렌더러/호버 상태/타입별 실행기는 이 저장소에서 새로 작성했다. QoLBar 방식은 사용성 방향이며 QoLBar 코드는 복사하거나 런타임 의존성으로 추가하지 않았다.

- [Dalamud 15.0.3.7](https://github.com/goatcorp/Dalamud/tree/c9dacb095340ebe6513f13af6c38b13517ae70e4), 고정 upstream revision `c9dacb095340ebe6513f13af6c38b13517ae70e4`, [라이선스 AGPL-3.0](https://github.com/goatcorp/Dalamud/blob/c9dacb095340ebe6513f13af6c38b13517ae70e4/LICENSE).
- 조사 파일: `Dalamud/Plugin/IDalamudPluginInterface.cs`, `Plugin/Services/IGameGui.cs`, `Game/Command/CommandManager.cs`. 공개 UI/지도 시그니처와 등록 명령의 핸들러 위임 동작을 확인했다. 명령 등록만으로 간접 채팅 차단을 보장하지 못하므로 임의 명령 실행을 배제했다.
- 소스 구현은 복사·변형하지 않았으며 공개 인터페이스 호출 계약 확인에 사용했다. 공개 API 문서도 열람했지만 버전이 바뀔 수 있으므로 위 revision과 실제 고정 KR 묶음의 DLL/XML을 기준으로 삼았다.
- 컴파일/실제 AssemblyRef 확인은 `build/dalamud-reference.json`의 assets revision `a96111f929280b45c84eb7fdf689830177627779` 묶음이다. upstream 태그와 KR 바이너리 소스 동일성을 가정하지 않았다. Lumina/Excel 지도·지역 행과 공유 아이콘도 이 고정 묶음의 공개 API만 사용한다. 바이너리·게임 자료는 배포물에 넣지 않는다.

조사 결과와 동작별 실행/차단 계약은 [EXECUTION.md](EXECUTION.md)에 있다. 대표 아이콘과 생성 프롬프트는 이번 구현에서 변경하지 않았다.

## 개발 골격

주 참고: [DuckbillBattleTrace](https://github.com/PlatyDuckbill/DuckbillBattleTrace/tree/3ed1e15ea67625f0442109ac6ff81ab0504a8ca5), 고정 revision `3ed1e15ea67625f0442109ac6ff81ab0504a8ca5`.

- `global.json`, `Directory.Build.props`, `build/dalamud-reference.json`, `build/DalamudReferences.targets`, `scripts/enter-dev.ps1`, `scripts/prepare-dalamud-reference.ps1`: 같은 SDK/낮은 KR 공통 컴파일 참조 정책을 그대로 사용한다.
- `UI/GameTheme.cs`, `UI/ThemeScope.cs`: namespace만 `DuckbillDock.Plugin.UI`로 바꿨다. 다른 플러그인의 DLL을 참조하지 않는다.
- Plugin 생명주기·설정/한영 리소스·GameDataProbe의 실제 내장 자료 대조 방식은 참고 후 최소 골격에 맞게 새로 작성했다. 전투 기록·게임 접근·관측 코드는 옮기지 않았다.
- `scripts/build.ps1`: 잠금 복원과 빌드 검증 흐름을 참고해 Dock 전용으로 작성했다. 호스트 DLL과 다른 Duckbill 의존성 유입도 검사한다.

추가 참고: [DuckbillTweak](https://github.com/PlatyDuckbill/DuckbillTweak/tree/8ff4af0d91252b1ee5472012537667de389176b5), revision `8ff4af0d91252b1ee5472012537667de389176b5`. 현재 사용자 지침과 SDK/API/참조 정책의 근거다.

해당 owner 저장소에는 위 revision 기준 프로젝트 전체 라이선스가 선언되어 있지 않다. 사용자가 자기 프로젝트의 자매 저장소 초기화를 요청한 범위에서 사용했다. 임의의 MIT/그 밖의 프로젝트 라이선스를 새로 부여하지 않았다. 의존 도구 라이선스는 `THIRD-PARTY-NOTICES.txt`를 따른다.

## 빌드 도구

| 도구 | 고정 버전 / 소스 revision | 라이선스 |
| --- | --- | --- |
| [Dalamud.NET.Sdk](https://github.com/goatcorp/Dalamud.NET.Sdk) | 15.0.0 / 18377d560976f9b200094b19441710486537433d | MIT |
| [DalamudPackager](https://github.com/goatcorp/DalamudPackager) | 15.0.0 / 827d88dca94996aebfbcbd35cfb371f9813bb82f | EUPL-1.2 |
| [DotNet.ReproducibleBuilds](https://github.com/dotnet/reproducible-builds) | 1.2.39 / 8714cf7b775ee8c13933c1e5bfbe1b9d1d9a9be4 | MIT |

패키지 nuspec의 버전/repository/license 메타데이터를 확인했다. 패키지 원본은 수정하지 않았다. 고정 KR 참조의 URL/revision/해시는 `build/dalamud-reference.json`에 있다. 컴파일 자료와 SDK는 커밋하지 않는다.

## 디자인

아이콘은 사용자 확정 시안을 내장 이미지 도구로 생성했다. 일반 오리너구리가 아닌 **파판 꼬마친구 오리부리**를 기준으로 했다. 특히 트윅 원본의 생김새를 우선했다.

| 참고 아이콘 | 고정 revision | 원본 SHA256 |
| --- | --- | --- |
| DuckbillTweak `assets/duckbilltweak-icon.png` | 8ff4af0d91252b1ee5472012537667de389176b5 | 853F8A8CE08E97332156E4AB5298927F73E135944223C77D766F3863DD103A3D |
| DuckbillCalendar `assets/duckbillcalendar-icon.png` | aa35a99f6dbb67a6ad01582efebf80c080d19675 | 31BD9F2C6613ED8F50E88480BB759EA094AB3A3583029085551A489FE88502B2 |
| DuckbillFisher `assets/duckbillfisher-icon.png` | b75c20832c7de01dfda94db9ec4796beffd803e7 | 8FF74CEB96779DF1630D2C5B88B0F7AEE13E3F75094E4ABBE1DE207FE2951081 |

위 아이콘은 캐릭터/그림체 참고 자료이며 파일 자체는 이 저장소에 복사하지 않았다. 생성 확정본은 `assets/source/duckbilldock-icon-master.png`에 바이트 변경 없이 보존했다. 빌드 아이콘/미리보기는 이를 크기만 변환한 것이다. 생성 프롬프트와 해시는 `assets/README.md`, `assets/icon-prompt.txt`에 있다.

실제 단축바 구조 조사에 사용한 공식 자료:

- [슬롯에 기술을 등록하는 화면](https://na.finalfantasyxiv.com/uiguide/know/know-action/action_how_to.html)
- [단축바 배열 변경](https://na.finalfantasyxiv.com/uiguide/know/know-hb/hotbar_shape.html)
- [바 번호/전환 설정](https://na.finalfantasyxiv.com/uiguide/know/know-hb/hotbar_pethotbar.html)
- [슬롯 시각 참고 원본](https://lds-img.finalfantasyxiv.com/uiguide/na/c2/bcda3f9676e92e2eb781140243a227f01676db.jpg)

2026-12-10 열람. 공식 스크린샷의 배포 라이선스는 별도로 확인되지 않았으며 화면 형태 참고에만 사용했다. 게임 아이콘이나 스크린샷 파일을 코드/배포물에 넣지 않았다. 캐릭터/게임/UI 원본 권리는 SQUARE ENIX에 있다.

## 2026-12-11 저장 매크로 읽기 API 참고

고정 KR 참조 SourceLink revision `d6397a76b3a63c2b247025dc296653182b718ca6`, FFXIVClientStructs MIT:

- [RaptureMacroModule](https://github.com/aers/FFXIVClientStructs/blob/d6397a76b3a63c2b247025dc296653182b718ca6/FFXIVClientStructs/FFXIV/Client/UI/Misc/RaptureMacroModule.cs)
- [UIModuleInterface](https://github.com/aers/FFXIVClientStructs/blob/d6397a76b3a63c2b247025dc296653182b718ca6/FFXIVClientStructs/FFXIV/Client/UI/UIModuleInterface.cs)
- [UIModule](https://github.com/aers/FFXIVClientStructs/blob/d6397a76b3a63c2b247025dc296653182b718ca6/FFXIVClientStructs/FFXIV/Client/UI/UIModule.cs)
- [Utf8String](https://github.com/aers/FFXIVClientStructs/blob/d6397a76b3a63c2b247025dc296653182b718ca6/FFXIVClientStructs/FFXIV/Client/System/String/Utf8String.cs)

2026-12-11 열람. 자료 구조와 공개 생성 바인딩의 선언을 참고했다. 원본 소스/시그니처/오프셋은 Plugin에 복사하지 않았으며, 관리 문자열 복사·허용 명령 검사·대기 실행기는 새로 작성했다. KR 디스크의 getter/배열/줄 구조와 별도로 대조했다. 쓰기/게임 매크로 실행 함수는 사용하지 않는다. 새 패키지 의존성을 추가하지 않았다.
## 업데이트 내역 UX 참고 — 2026-12-12

- https://github.com/PlatyDuckbill/DuckbillCalendar/blob/aa35a99f6dbb67a6ad01582efebf80c080d19675/src/DuckbillCalendar.Plugin/UI/ReleaseNotesPanel.cs
  - 고정 revision: aa35a99f6dbb67a6ad01582efebf80c080d19675. 이 체크아웃에는 프로젝트 LICENSE/COPYING 선언이 없다.
- https://github.com/PlatyDuckbill/DuckbillFisher/blob/b75c20832c7de01dfda94db9ec4796beffd803e7/src/DuckbillFisher.Plugin/UI/ChangelogWindow.cs
  - 고정 revision: b75c20832c7de01dfda94db9ec4796beffd803e7. 저장소 LICENSE: AGPL-3.0.

사용자 요청의 '다른 것들처럼'에 해당하는 별도 내역 창·새 업데이트 표시·설정 열 때 미확인 내역 표시라는 UX를 참고했다. 원본 구현/문구/아이콘을 복사하지 않고 DuckbillDock의 WindowSystem·테마·한영 리소스·저장 경로에 맞춰 새로 구현했다. 다른 저장소는 읽기만 했으며 런타임 의존성은 없다.
