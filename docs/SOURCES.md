# 출처와 가공 기록

2026-12-10 초기화. 다른 저장소의 파일은 읽기만 했으며 변경하지 않았다.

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
