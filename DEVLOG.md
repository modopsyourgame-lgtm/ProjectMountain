# ProjectMountain 개발 이력

## 2026-11-26 · 2단계 — 플레이어, 도구, 자루, 판매

- Unity 컴파일 오류 0건. PlayMode 2/2. 자루가 모자란 굴착의 부피 불변, 미보유 도구 선택 거부, 판매 금액과 자루 초기화 확인.
- 캐릭터 컨트롤러와 새 Input System을 연결하고, 씬의 카메라를 플레이어 시점에 사용. 조준한 삼각형의 재질 ID로 도구 제한을 판정.
- uGUI HUD와 TextMesh Pro Essential Resources를 연결. 한글 폰트로 Noto Sans KR 사용(OFL 파일 포함).

## 2026-11-26 · 1단계 — 지형, 산, 재질

- Unity 6000.3.14f1 컴파일 오류 0건. EditMode 3/3, PlayMode 1/1.
- 초기 부피 66,184.625m³. 원뿔 이론값 67,020.643m³ 대비 −1.25%. 흙 75.00%, 자갈 10.00%, 바위 10.00%, 화강암 5.00%.
- 드릴 1회 10.20ms CPU(밀도 변경·청크 메시 및 물리 재생성 포함), 해당 프레임 25.59ms. Windows Unity Editor, 배치 PlayMode, 그래픽 비활성.
- 기존 씬 GUID를 유지한 채 ProjectMountain 씬으로 변경. 기술 참고는 Unity Mesh 및 MeshCollider 공유 메시 문서, Unity의 art-direction·scene-lighting·placeholder-assets 가이드.
