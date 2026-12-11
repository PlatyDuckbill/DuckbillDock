# DuckbillDock 공용 배포

소스와 GitHub Release는 DuckbillDock에서, 설치 목록은 DuckbillRepo에서 관리한다. 사용자의 공용 저장소 지정을 반영한 최신 절차이며 이전 별도 repo.json 배포 방식은 종료했다. 공식 Dalamud 목록에는 등록하지 않는다.

설치 주소:

```text
https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json
```

## 패키지 준비

```powershell
./scripts/build.ps1 -Configuration Debug
./scripts/package.ps1
```

package.ps1은 Release 잠금 복원·빌드·실제 DLL 검사 후 다음을 만든다.

- `DuckbillDock-<version>.zip`: 명시적으로 지정한 런타임 7개 파일만 포함한다.
- `DuckbillDock-<version>.zip.sha256`: 실제 ZIP의 해시와 파일명이다.
- `release.json`: 공용 자동화가 읽을 단일 배포 객체이다. Dalamud 설치 URL이 아니다.

설치/갱신 링크는 고정 버전 ZIP, 아이콘은 같은 태그의 assets PNG를 가리킨다. 테스트 채널 링크는 넣지 않는다. SDK의 중간 latest.zip은 사용하지 않는다.

## 공개 순서

1. 코드·설명·패키징을 커밋/푸시하고 새 버전 태그로 Release를 준비한다.
2. 검사한 버전 ZIP과 같은 이름의 .sha256을 공개 일반 Release에 올린다. 공용 자동화는 초안/사전 공개를 받지 않으므로 검증기를 약화하지 않는다. 인게임 미확인 항목은 Release 노트에 그대로 명시한다.
3. 익명 다운로드의 크기/해시/내부 JSON/DLL과 태그 아이콘을 확인한다. 기존 태그/첨부물을 덮어쓰지 않는다.
4. 생성한 단일 객체를 이 저장소 `repo/release.json`에 커밋/푸시한다. 개별 배열 설치 목록을 만들지 않는다.
5. 최초 등록만 DuckbillRepo sources.json에 Dock 소스와 repo/release.json 경로를 추가한다. 공용 스크립트의 원본/ZIP/체크섬/DLL/아이콘 검사와 -Check를 통과해야 게시한다.
6. DuckbillRepo Actions 성공과 공개 pluginmaster.json의 DuckbillDock 버전·원본 필드 일치를 확인한다. 이후 배포는 Dock의 배포 객체 갱신과 공용 동기화만 수행한다.

자동 테스트와 사용자 게임 환경 자동 설치는 이 절차에 포함하지 않는다. 실제 Dalamud 설치·인게임 확인은 별도다. 다른 개별 플러그인의 소스/Release는 수정하지 않는다.
