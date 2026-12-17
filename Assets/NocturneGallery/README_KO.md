# NOCTURNE — 원화 포트폴리오 전시공간

입장 로비와 전시실이 석조 아치로 나뉘는 어두운 판타지 갤러리입니다.
짙은 자주색 석벽, 금색 액자, 와인색 카펫, 촛불 벽등, 샹들리에, 감상 벤치로 구성했습니다.

## 설치와 씬 생성

1. Unity 6.3의 기존 **URP 3D 프로젝트**를 엽니다.
2. `NocturneGallery.unitypackage`를 더블클릭하거나 Unity의 `Assets > Import Package > Custom Package`에서 가져옵니다. 소스 ZIP을 사용하는 경우 ZIP 안의 `Assets/NocturneGallery` 폴더를 프로젝트의 `Assets` 안에 복사합니다.
3. 스크립트 컴파일이 끝나면 `Tools > Nocturne Gallery > Create Exhibition Scene`을 선택합니다.
4. 현재 씬에 저장하지 않은 내용이 있다면 Unity가 먼저 저장 여부를 확인합니다. 취소하면 생성하지 않습니다.
5. 생성된 씬에서 Play를 누르고 Game 화면을 클릭합니다.

씬과 재질, 천장 메시가 `Assets/NocturneGallery/Generated/Nocturne_날짜_시간/`에 저장됩니다. 생성 메뉴를 다시 실행하면 새 폴더와 새 씬을 만듭니다. 기존 씬, 프로젝트 설정, Build Settings는 자동으로 변경하지 않습니다.

**이 패키지는 씬 생성 도구입니다. 미리 생성된 `.unity` 씬이나 실행 파일은 포함하지 않습니다.** 현재 작업 환경에서 Unity 편집기 연결, 라이선스 클라이언트 접근이 제한되어 실제 씬 생성·Play Mode·화면 검증·Player 빌드를 실행하지 못했습니다. 아래 컴파일 검증만 완료했습니다.

## 공간 구성

| 구역 | 크기와 구성 |
| --- | --- |
| 입장 공간 | 약 10 × 8m. 안내 데스크, 전시 안내판, 카탈로그, 촛불, 달빛 창, 입장 카펫 |
| 연결 공간 | 통과 폭 약 4.5m인 석조 아치. 전시실 표지와 금색 인레이 |
| 전시 공간 | 약 14 × 18m. 측면 액자 8개와 정면 액자 2개, 중앙 감상 벤치 2개 |
| 천장과 조명 | 아치형 천장, 샹들리에 3개, 액자별 조명, 촛불 벽등과 푸른 주변광 |
| 관람 | 1인칭 이동, 벽·바닥·가구 충돌, 작품 확대 보기, 입구로 돌아가기 |

## 조작

| 입력 | 동작 |
| --- | --- |
| 화면 클릭 | 마우스 시점 조작 시작 |
| WASD / 방향키 | 이동 |
| 마우스 | 둘러보기 |
| Shift | 빠르게 이동 |
| E | 가까운 액자 정면을 보고 작품 확대 / 확대 닫기 |
| Esc | 확대 닫기 / 마우스 놓기 |
| R | 입장 지점으로 돌아가기 |

관람용 안내는 영문입니다. 패키지에 외부 폰트를 포함하지 않으며 Unity 기본 폰트를 사용합니다.

## 원화 연결과 교체

기존 프로젝트의 `Assets/CharacterPortfolioKit/Textures/`에서 확인한 다음 원화를 자동으로 찾아 연결합니다. 원본 파일을 수정하거나 패키지 안에 복제하지 않습니다.

| 캐릭터 | 원화 | 설정 / 과정 시트 |
| --- | --- | --- |
| Red | `01_Red_Cutout.png` | `01_Red_FullSheet.jpg` |
| Thorn | `02_Thorn_Cutout.png` | `02_Thorn_FullSheet.jpg` |
| Wing | `03_Wing_Cutout.png` | `03_Wing_FullSheet.jpg` |
| Agent | `04_Agent_Cutout.png` | `04_Agent_FullSheet.jpg` |
| Shark | `05_Shark_Cutout.png` | `05_Shark_ProcessSheet.jpg` |

같은 이름의 파일을 `Assets/NocturneGallery/Artworks/`에 넣으면 이 폴더를 먼저 사용합니다. 파일이 없으면 안내 문구가 있는 빈 액자를 만듭니다.

생성 후에는 Hierarchy의 `02 Exhibition - Framed Artworks` 아래에서 액자를 선택하고 **Gallery Artwork > Artwork**에 원하는 Texture2D를 끌어 넣으면 됩니다. `Title`, `Description`, `Catalogue Number`도 바꿀 수 있습니다. 이미지는 여백 안에 원본 비율로 맞춰지며 자르거나 늘리지 않습니다. 원화는 Unlit 재질로 표시하여 주변 조명의 색에 영향을 받지 않습니다. 설정을 바꾼 뒤 씬을 저장하세요.

## 편집과 호환성

- 모든 벽, 액자, 기둥, 가구, 조명은 일반 Unity GameObject로 생성되어 개별 편집할 수 있습니다.
- Unity 6.3.23f1, URP 17.3, uGUI 2.0, Input System 1.20의 로컬 라이브러리를 기준으로 작성했습니다.
- New Input System과 Legacy Input Manager를 조건부 컴파일로 지원하며 입력 프로젝트 설정을 바꾸지 않습니다.
- uGUI 패키지가 필요합니다. 확인된 기존 프로젝트에는 설치되어 있습니다.
- Built-in 파이프라인은 Standard / Unlit 셰이더 경로를 제공합니다. HDRP는 지원하지 않으며 감지하면 생성 전에 중단합니다.
- 원본 씬은 보존됩니다. 전시 씬을 빌드하려면 원하는 씬을 Build Profiles의 Scene List에 직접 추가하세요.
- 패키지 가져오기나 코드 컴파일만으로 씬을 자동 생성하지 않습니다. 생성 메뉴를 직접 눌러야 합니다.
- 설치 취소 시 새로 가져온 `Assets/NocturneGallery` 폴더만 제거하면 됩니다. 이 폴더에 사용자가 추가한 원화나 편집본이 있다면 먼저 별도로 보관하세요.

## 검증 상태

- Unity 6.3의 실제 엔진·에디터·uGUI 라이브러리로 C# 컴파일 성공.
- New Input System / Legacy Input Manager 각각 컴파일 성공.
- 패키지의 경로, GUID, 메타파일, 원본과 패키지 내 소스의 해시 일치 확인.
- 실제 Unity 씬 생성, 렌더 결과, 충돌 동작, 관람 UI, Player 빌드는 아직 실행 검증하지 못했습니다.

오류 없이 생성되어도 조명 밝기와 글자 크기 등은 실제 Game 화면에서 최종 확인이 필요합니다.
