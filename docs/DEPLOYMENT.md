# DuckbillDock 배포

이 저장소의 GitHub Release와 `repo.json`만 사용한다. 공식 Dalamud 저장소나 다른 Duckbill 저장소는 수정하지 않는다. 공개 배포는 사용자의 명시적 배포 요청이 있을 때 진행한다.

## 패키지 준비

```powershell
./scripts/build.ps1 -Configuration Debug
./scripts/package.ps1
```

package.ps1은 Release 잠금 복원·빌드·실제 DLL 리소스/참조/매니페스트/아이콘 검사를 수행하고 `artifacts/release/<version>-<timestamp>`에 다음을 만든다.

- `latest.zip`: Plugin/Core DLL, deps, 매니페스트, 한국어 리소스, 대표 아이콘, 고지문만 포함한다. 호스트 DLL·PDB·캐시·사용자 이미지는 포함하지 않는다.
- `SHA256SUMS.txt`: 실제 ZIP의 SHA256.
- `repo.json`: 고정 버전 Release의 ZIP을 가리키는 설치 목록.

SDK가 별도로 만드는 중간 `bin/Release/DuckbillDock/latest.zip`은 업로드하지 않는다. 직접 만든 ZIP의 항목 목록과 각 파일 해시, 내부 매니페스트와 다운로드 링크를 확인한다.

## 공개 순서

1. 완료한 소스·문서·스크립트만 명시적으로 스테이징하고 커밋/푸시한다. 빌드 산출물과 자격 증명은 커밋하지 않는다.
2. 해당 커밋으로 `v<version>` 초안 Release를 만들고 검사한 `latest.zip`, `SHA256SUMS.txt`를 올린다. 고정 태그를 재사용하거나 기존 배포물을 덮어쓰지 않는다.
3. Release를 공개하고 실제 공개 URL에서 ZIP을 내려받아 SHA256과 항목/내부 버전을 다시 확인한다. 첫 0.1.0.0은 사전 배포로 표시한다.
4. 검사한 생성 설치 목록을 저장소 루트 `repo.json`에 반영해 별도 커밋/푸시한다. 파일을 공개하기 전에 대상 다운로드가 열려 있어야 한다.
5. 공개 `repo.json`의 이름·버전·API·설치/갱신 링크와 Release 첨부물을 확인한다.

설치 주소:

```text
https://raw.githubusercontent.com/PlatyDuckbill/DuckbillDock/main/repo.json
```

배포 노트는 `docs/RELEASES/<version>.md`를 사용한다. 빌드·오프라인 검사·인게임 확인·공개 배포를 구분하고 미확인 항목을 유지한다. 자동 테스트와 사용자 게임 환경 자동 설치는 배포에 포함하지 않는다.
