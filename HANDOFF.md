# ProjectMountain 인수인계

## 기획

- 흙·돌·나무로 이루어진 산을 손으로 끝까지 치우는 1인칭 프로토타입. 광원은 따뜻한 낮, 하늘은 옅은 청회색, 산의 단면은 녹색·갈색·회갈색·회색 계열의 플랫 셰이딩.
- [Potato Please](https://store.steampowered.com/app/5266240/Potato_Please/)에서 1인칭 수작업과 도구 업그레이드의 리듬을, [Needle In A Haystack Simulator](https://store.steampowered.com/app/5159870/Needle_in_A_Haystack_Stimulator/)에서 대량의 재료 사이에서 작은 목표물을 발견하는 구도를 참고.

## 고칠 것

- 수치 사양과 플레이 체감 검토 후 GameBalance 조정.

## 고친 것

- 원뿔형 산, 네 재질의 분포, 재질별 굴착 제한, 변경된 청크 메시·콜라이더 재생성.

## 다음 목표

- 2단계. 이동, 도구, 자루, 판매.

## 확인 필요

- 바늘 찾기 참고작은 동일한 제목의 작품이 여럿 있어 Steam의 Studio Bitdot 작품으로 해석.
- 굴착 부피는 1m 재질 셀마다 0.5m 간격으로 배치한 밀도 샘플을 합산. 부피는 이 밀도 모델에서 정확하고 표면 메시가 그 근사 경계를 표시.
- 같은 구로 반복 굴착하면 일반 재질은 두 번째부터 0m³. 화강암은 1회당 절반이므로 두 번째에 남은 절반을 제거.
