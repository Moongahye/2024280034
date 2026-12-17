# 기존 원화 전시 씬 — E키 상호작용 수정 도구

확인한 `Assets/Scene/mungahye.unity`와 기존 스크립트·액자 프리팹을 기준으로 만든 수정 도구입니다.
현재 열린 씬에 문, 액자 감상, 입구 안내책, 한글 조작 안내를 추가합니다.

## 적용: 3단계

1. 기존 Unity 프로젝트에서 수정할 `mungahye` 씬을 열고 Play를 중지합니다.
2. `ExistingGalleryInteractionFix.unitypackage`를 가져옵니다. 소스 ZIP을 쓰는 경우 그 안의 `Assets/GalleryInteractionFix`를 프로젝트의 Assets에 복사합니다.
3. `Tools > Portfolio Gallery > Interactions > Apply to Current Scene`을 실행합니다.

스크립트 컴파일이 끝나면 메뉴가 나타납니다. 적용 전에 현재 씬의 상태를 `Assets/GalleryInteractionFix/Backups/`에 저장하고, 연결을 마친 뒤 현재 씬을 저장합니다. 결과 내역은 `Assets/GalleryInteractionFix/Reports/`에 기록됩니다.

**아직 실제 프로젝트에 적용된 상태는 아닙니다.** 이 작업 환경에서는 Unity CLI 연결이 제한되고 Windows 앱 제어도 시작되지 않아, 실행 가능한 수정 코드와 가져오기 패키지까지 제작했습니다. 실제 씬 적용, Play Mode, 렌더 화면, 문 충돌과 액자별 상호작용은 검증하지 못했습니다.

## 추가되는 기능

| 대상 | 동작 |
| --- | --- |
| 기존 연결 통로와 좌우 전시실 문틀 | 문짝을 추가하고 E키로 열기·닫기. 플레이어 또는 움직이는 물체가 회전 경로에 있으면 정지 |
| 기존 Exhibit와 액자 프리팹 | 화면 중앙의 대상을 E키로 감상. 기존 이미지·Sprite·RenderTexture를 가져와 표시 |
| 입장 지점의 안내책 | E키로 읽기. 소개·관람 동선·조작 안내의 3페이지 |
| 입장 지점 옆 벽 | 한글 조작 안내판. E키로 크게 읽기 |
| 감상 창 | E / Esc / 닫기 버튼으로 닫기. 읽는 동안 기존 플레이어 이동·시점 조작 정지 |
| 도움말 | F1로 한글 조작 안내 열기 |

## 조작

| 입력 | 기능 |
| --- | --- |
| WASD | 기존 플레이어 이동 |
| 마우스 | 기존 시점 회전 |
| E | 문 열기·닫기, 작품 감상, 안내 읽기, 열린 감상 창 닫기 |
| Esc | 열린 창 닫기 / 마우스 해제·관람 재개 |
| 화면 클릭 | 마우스를 해제한 상태에서 관람 재개 |
| ← / → | 책의 이전·다음 페이지 |
| F1 | 조작 도움말 |

## 기존 씬에 맞춘 처리

- 기존 FirstPersonMover의 이동 속도, 시점 속도와 시작 위치를 사용합니다.
- 현재 씬에서 기존 PlayerInteractor 컴포넌트를 교체하여 E 입력이 두 번 처리되지 않게 합니다. 원본 C# 파일은 변경하지 않습니다.
- 기존 Exhibit 패널의 이미지와 설명을 읽어 새 감상 창에 연결합니다. 기존 패널과 prompt는 숨깁니다.
- `Frame_숫자_...`, `Sheet_16x9`, `__ArtworkReplaceMe` 액자를 찾아 감상용 이미지를 연결합니다. 비어 있는 그룹은 유지하고 결과 보고서에 적습니다.
- 기존 트리거 안에서 시작하는 시선도 처리하며, 앞에 막힌 벽이 있으면 그 뒤 대상을 선택하지 않습니다.
- 씬의 큰 배율에 맞춰 상호작용 거리와 안내물을 배치합니다. 문 경첩은 배율 1의 별도 부모 아래에서 회전해 비균일 배율로 모양이 찌그러지는 것을 피합니다.
- 기존 SceneZone이 있으면 같은 E 입력 흐름에 연결합니다. 이동할 씬은 프로젝트의 Build Profiles Scene List에 포함되어 있어야 합니다.
- 플레이어 시점을 덮는 별도의 일반 카메라는 비활성화합니다. 작품용 RenderTexture 카메라는 유지합니다. 해당 변경은 결과 보고서에 기록합니다.
- 프로젝트의 NEXONLv1GothicRegular 또는 Galmuri 한글 폰트를 사용합니다. 폰트나 원화를 패키지에 복제하지 않습니다.
- 다른 씬, 기존 원화 파일, 조명과 벽 배치는 바꾸지 않습니다. 프로젝트의 입력 설정도 바꾸지 않습니다.

## 적용 후 조정

### 작품 설명과 이미지

액자 또는 기존 Exhibit 오브젝트의 **Gallery Target**에서 `Title`, `Description`, `Images`를 편집합니다. 이미지가 여러 개면 감상 창에서 페이지를 넘길 수 있습니다. 이미지 비율은 유지합니다.

이름이 다른 액자를 수동 연결하려면 해당 액자를 선택한 뒤 `Tools > Portfolio Gallery > Interactions > Make Selected Frame Interactable`을 사용하고 이미지를 확인합니다.

### 안내책 내용

Hierarchy의 `GALLERY_INTERACTIONS__Added > Entry_GuideBook`을 선택합니다. **Gallery Target > Pages**에서 3페이지의 내용을 수정할 수 있습니다.

### 벽 안내판 위치

입장 지점 옆 벽을 자동으로 찾지 못하면 보고서에 적습니다. 원하는 Collider가 있는 벽을 선택하고 `Tools > Portfolio Gallery > Interactions > Place Controls On Selected Wall`을 누르세요. 이미 안내판이 있으면 그 안내판을 옮깁니다. 변경 후 씬을 저장하세요.

### 문과 거리

`GALLERY_INTERACTIONS__Added` 아래의 Door 오브젝트에서 **Gallery Door > Open Angle / Degrees Per Second**를 조정합니다. Player의 **Gallery Interaction Controller > Reach**에서 E키 감지 거리를 조정합니다.

메뉴를 다시 실행해도 기존 문·안내책·안내판을 중복 생성하지 않습니다. 등록된 Gallery Target의 사용자가 편집한 액자 내용은 유지합니다.

## 확인할 항목

1. Play 후 화면이 기존 플레이어 시점인지 확인합니다.
2. 세 문틀의 문을 각각 양쪽에서 열고 닫아 봅니다. 닫히는 문 앞에 서면 회전이 멈추는지 확인합니다.
3. 실제 액자를 하나씩 바라보고 E 안내, 맞는 원화 표시, E/Esc 닫기를 확인합니다.
4. 안내책의 3페이지와 벽 안내를 읽고, 닫으면 WASD/마우스가 다시 작동하는지 확인합니다.
5. 빈 액자나 별도 이름의 액자는 위의 수동 연결 메뉴로 연결합니다.

## 검증 범위

Unity 6000.3.23f1의 실제 엔진·에디터·uGUI·Input System DLL을 사용해 Runtime과 Editor 코드를 분리 컴파일했습니다. New Input System과 Legacy Input Manager 두 구성 모두 컴파일을 통과했습니다.

컴파일 성공은 실제 Play 동작 검증을 대신하지 않습니다. 이 환경에서는 Unity 실행 검증을 진행하지 못했으므로 적용 후 위 항목을 확인해야 합니다.

원복하려면 Backups의 적용 전 씬을 열어 확인하고, 필요하면 원래 씬 경로로 Save As 합니다. 백업은 적용 직전의 저장하지 않은 씬 변경도 포함하도록 작성했습니다.
