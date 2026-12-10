# 확정 대표 아이콘

사용자가 2026-12-10 최종 승인한 **DuckbillDock** 아이콘. 오리부리가 큰 빈 4×2 단축바를 내려다보며 한 칸을 선택한다. 슬롯에 실제 기술 그림을 넣지 않고, 옅은 블록·금빛·소량의 반짝임을 사용했다.

- `source/duckbilldock-icon-master.png`: 승인한 생성 원본, 1280×1280 RGBA. 바이트 변경 없이 보존.
- `duckbilldock-icon.png`: 512×512 RGBA, 플러그인/README용.
- `previews/duckbilldock-128.png`, `previews/duckbilldock-64.png`: 축소 가독성 확인용.
- `icon-prompt.txt`: 마지막 생성 편집의 프롬프트와 입력 역할. 내장 `image_gen` 사용, CLI/API 대체 경로 미사용.

후처리는 Windows System.Drawing의 HighQualityBicubic 축소뿐이며, 구도/색/알파를 별도로 편집하지 않았다. 배경은 투명 PNG다. 슬롯은 생성본의 옅은 유리 느낌이며, 슬롯 내부의 실제 alpha 투명도를 기능적으로 사용하지 않는다.

원본 SHA256: `C4D7AE203B8A05671544279F221831F5CBC5415A4ED2627D331F6741AF73938F`

512px SHA256: `B6145C8CC6F97B070BBA0EBE54074807DBD0F33D0E98B3983ACD5B59030BDFEF`

캐릭터·그림체 참고 출처는 [코드·디자인 출처](../docs/SOURCES.md)를 따른다. 기존 Duckbill 저장소의 아이콘은 덮어쓰지 않았다.
