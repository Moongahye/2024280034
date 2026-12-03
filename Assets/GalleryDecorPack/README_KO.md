# Gallery Decor — 전시관 소품 14종

보내주신 **검은 벽 / 짙은 목재 바닥 / 붉은 카펫**에 맞춘 별도 장식 에셋입니다. 흑색 금속과 샴페인 골드를 공통 재질로 사용하고, 6번 방에는 청록색, 8번 방에는 연보라색 포인트를 더했습니다.

## 바로 사용하기

1. `Assets/GalleryDecor` 폴더를 유니티 프로젝트의 `Assets` 안으로 복사합니다.
2. 임포트와 컴파일이 끝나면 **Tools → Gallery Decor → Build Props and Room Sets**를 실행합니다.
3. 새로 생기는 `Generated/Props`에서 필요한 프리팹을 씬으로 끌어 넣습니다.
4. 묶음으로 배치하려면 `Generated/RoomSets`의 `Entrance_Decor`, `MainGallery_Decor`, `Corridor_Decor`, `Marine06_Decor`, `Maid08_Decor`를 사용하세요.

이전 `CharacterGallery` 폴더와 별개로 동작합니다. 다시 생성하면 새 `Generated` 폴더를 만들어 기존에 수정한 프리팹이나 재질을 덮어쓰지 않습니다. 생성 작업은 임시 프리뷰 씬에서 진행하며 기존 씬에 오브젝트를 자동으로 넣지 않습니다.

## 소품 목록

| 파일 | 소품 | 권장 위치 |
|---|---|---|
| `01_WallPanel.fbx` | 골드 선을 두른 벽 하단 패널 | 액자 아래, 복도 양쪽 |
| `02_CornerPilaster.fbx` | 슬림 기둥 장식 | 메인 전시실 벽 끝, 모서리 |
| `03_WallSconce.fbx` | 따뜻한 빛의 케이지 벽등 | 액자 사이, 입구와 복도 벽 |
| `04_PictureLight.fbx` | 3구 액자 조명 | 액자 상단 |
| `05_GalleryBench.fbx` | 버건디 벤치 | 큰 전시실의 양옆 벽 근처 |
| `06_RopeBarrier.fbx` | 골드 포스트와 벨벳 로프 | 등신대 앞쪽 관람 경계 |
| `07_InfoLectern.fbx` | 낮은 안내대 | 입구 한쪽 |
| `08_CornerPlanter.fbx` | 차분한 잎색의 화분 | 입구·전시실 구석 |
| `09_DoorSurround.fbx` | 골드 포인트 문틀 | 작은 방 입구 |
| `10_EntranceSign.fbx` | CHARACTER GALLERY 간판 | 입구 위쪽 |
| `11_MarineSpecimen.fbx` | 상어 턱 표본 진열장 | **6번 방** 벽 쪽 |
| `12_MarineSonar.fbx` | 원형 소나 콘솔 | **6번 방** 구석 |
| `13_MaidTeaCart.fbx` | 주전자·찻잔이 있는 티 카트 | **8번 방** 벽 쪽 |
| `14_MaidHaloClock.fbx` | 헤일로 형태의 시계 | **8번 방** 구석 |

파일 앞의 01~14는 **소품 번호**입니다. `05_GalleryBench`는 벤치이며, 제외하신 5번 캐릭터를 의미하지 않습니다. 참고 배치에는 캐릭터 01·02·03·04·06·07·08만 사용했습니다.

## 지금 구조에 배치하는 방법

- **입구:** 간판 1개, 안내대 1개, 화분 1개를 벽 쪽에 놓고 벽등을 더합니다.
- **붉은 카펫 복도:** 바닥 중앙에는 물건을 추가하지 않고, 양쪽 벽 하단 패널과 벽등으로 연결감을 만듭니다.
- **큰 전시실:** 액자 사이에 벽등, 액자 위에 조명을 배치합니다. 벤치는 양옆으로 보내고 등신대 앞의 로프는 통로를 가로막지 않도록 조정합니다.
- **6번 방:** 해양 표본과 소나 콘솔을 낮은 벽 쪽에 놓습니다. 청록 조명은 캐릭터보다 눈에 띄지 않도록 은은하게 유지합니다.
- **8번 방:** 티 카트와 헤일로 시계를 벽 쪽에 놓고, 연보라색 포인트를 소량 사용합니다.

`Marine06_Decor`와 `Maid08_Decor`는 독립된 묶음이므로 실제 방 위치에 맞춰 좌우를 바꿔 사용할 수 있습니다.

## 크기·피벗·충돌

- **1 Unity unit = 1m**를 기준으로 모델링했습니다.
- 대부분의 오브젝트는 바닥 중심이 피벗입니다. **벽등, 액자 조명, 간판은 벽 부착점의 중심**이 피벗입니다.
- 앞면은 **로컬 -Z**입니다. 왼쪽 벽에서 실내를 향하게 하려면 Y 회전 -90°, 오른쪽 벽에서는 +90°를 기준으로 조절하세요.
- 벽 패널은 폭 약 1.64m·높이 1.07m, 기둥은 높이 약 2.65m, 벤치는 폭 1.46m입니다.
- 문틀은 폭 1.68m·높이 2.64m, 내부 폭은 약 1.3m입니다. 기존 출입구 크기에 맞춰 조정하세요.
- 생성 프리팹에는 BoxCollider가 붙습니다. **문틀은 양쪽 기둥과 상단에만 콜라이더를 만들어 가운데 통로를 막지 않습니다.** Rigidbody는 추가하지 않습니다.
- 모델은 재질별로 메시를 합쳤습니다. Blender 원본에서는 세부 부품을 따로 편집할 수 있습니다.

## 재질과 조명

`Generated/Materials`에서 공통 재질을 바꾸면 해당 재질을 사용하는 소품에 함께 반영됩니다.

| 재질 | 역할 |
|---|---|
| `GD_Graphite` / `GD_Brass` | 공통 흑색 금속 / 골드 테두리 |
| `GD_Walnut` / `GD_Burgundy` | 목재 / 벨벳·벤치 포인트 |
| `GD_WarmGlow` | 벽등과 액자 조명 발광 면 |
| `GD_Teal` / `GD_TealGlow` / `GD_LimeGlow` | 6번 방 색과 발광 면 |
| `GD_Lavender` / `GD_LavenderGlow` | 8번 방 색과 발광 면 |
| `GD_Glass` | 표본 진열장의 반투명 유리 |

기본 생성 메뉴는 벽등·액자 조명·해양 진열장에 실제 Light 컴포넌트도 추가합니다. 발광 재질만 사용하려면 **Build Without Real Lights**를 실행하세요. 기본 조명은 실시간 그림자를 끈 상태입니다. 이미 설치한 조명이 있다면 겹치는 Light를 끄거나 Intensity와 Range를 조절하면 됩니다. 미리보기와 실제 프로젝트의 노출·조도는 렌더 파이프라인과 조명 설정에 따라 달라집니다.

소나 화면, 시계, 찻잔은 장식용 고정 모델입니다. 시계 애니메이션이나 콘솔 상호작용은 포함하지 않습니다.

## 배치 미리보기와 원본

- `Previews/01_All_14_Props.png`: 실제 제작한 소품 전체.
- `Previews/02_Layout_Placement_Preview.png`: 보내주신 방 연결 구조를 참고한 배치 예시.
- `Previews/03_Marine06_and_Maid08_Props.png`: 6번·8번 방 전용 소품 상세.
- `Source/GalleryDecor.blend`: 소품 원본. `SOURCE_PARTS` 아래 컬렉션에서 부품별 편집이 가능합니다.
- `Source/ReferenceLayout_Illustrative.blend`: 참고 배치 원본. 일부 벽을 낮춰 내부가 보이게 구성했습니다.

**정확한 씬 치수와 Unity 프로젝트를 받지 않았으므로 참고 배치는 실측 도면이나 실제 씬 수정 결과가 아닙니다.** `ReferenceLayout_DecorationOnly.prefab`도 참고 치수의 장식 배치입니다. 실제 프로젝트에는 개별 소품이나 방별 묶음을 옮겨 크기와 위치를 맞추는 것을 권장합니다. 벽·바닥·카펫·캐릭터 시트는 참고 장면용이며, 새 Unity 소품 패키지는 기존 공간과 전시물을 교체하지 않습니다.

## 검증 및 지원 범위

자동 프리팹 생성 도구는 Unity 2022.3 / Unity 6의 **Built-in 및 URP**용입니다. HDRP는 FBX 모델을 직접 임포트하고 해당 파이프라인 재질을 지정해 사용할 수 있습니다.

FBX 재임포트 검사, 미터 단위와 축 방향, 재질 이름·메시·크기를 확인하고 `FBX_Validation.json`에 기록했습니다. C#은 구문 검사를 수행했습니다. **이 작업 환경에는 Unity 에디터가 없어서 Unity 내 컴파일과 플레이 모드 실행은 검증하지 못했습니다.**

정확한 크기·삼각형 수는 `Asset_Specifications.json`, 자동 생성과 배치 수치는 `Assets/GalleryDecor/Config/GalleryDecor.json`에 있습니다.

구현 참고: [Preview Scene](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.EditorSceneManager.NewPreviewScene.html), [PrefabUtility](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PrefabUtility.InstantiatePrefab.html).
