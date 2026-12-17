using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ExistingGalleryFix.Editor
{
    public static class ExistingGalleryInstaller
    {
        private const string Folder = "Assets/GalleryInteractionFix";
        private const string MarkerName = "GALLERY_INTERACTIONS__Added";
        private const string UndoName = "Add gallery interactions";
        private static Material wood, brass, paper;
        private static Font font;
        private static Scene scene;
        private static List<string> report;

        [MenuItem("Tools/Portfolio Gallery/Interactions/Apply to Current Scene", priority = 100)]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorUtility.DisplayDialog("전시 상호작용", "Play를 중지하고 실행해 주세요.", "확인"); return; }
            scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            { EditorUtility.DisplayDialog("전시 상호작용", "수정할 기존 씬을 먼저 저장해 주세요.", "확인"); return; }
            var movers = All<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "FirstPersonMover" && b.gameObject.activeInHierarchy).ToArray();
            if (movers.Length != 1)
            { EditorUtility.DisplayDialog("플레이어 확인", "기존 FirstPersonMover가 있는 활성 플레이어가 한 명인 씬에서 실행해 주세요.\n현재 감지: " + movers.Length, "확인"); return; }
            var mover = movers[0];
            var cameraProperty = new SerializedObject(mover).FindProperty("cam");
            var cameraTransform = cameraProperty != null ? cameraProperty.objectReferenceValue as Transform : null;
            var camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : mover.GetComponentInChildren<Camera>(true);
            var body = mover.GetComponent<CharacterController>();
            if (camera == null || body == null)
            { EditorUtility.DisplayDialog("플레이어 확인", "기존 플레이어의 Camera와 CharacterController 연결을 확인해 주세요.", "확인"); return; }
            font = FindKoreanFont();
            if (font == null)
            { EditorUtility.DisplayDialog("한글 폰트 필요", "프로젝트에 한글 Font(.ttf/.otf)를 넣어 주세요. 기존 NEXONLv1Gothic 또는 Galmuri 폰트를 우선 사용합니다.", "확인"); return; }

            EnsureFolder(Folder + "/Backups");
            string backup = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Backups/" + scene.name + "_before_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            if (!EditorSceneManager.SaveScene(scene, backup, true))
            { EditorUtility.DisplayDialog("백업 실패", "기존 씬 백업을 저장할 수 없어 적용을 중단했습니다.", "확인"); return; }
            report = new List<string> { "기존 씬: " + scene.path, "백업: " + backup };
            Undo.IncrementCurrentGroup(); int undoGroup = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName(UndoName);
            try
            {
                EditorUtility.DisplayProgressBar("기존 전시 씬 수정", "현재 씬의 액자와 기존 E키 연결을 확인하고 있습니다.", .15f);
                var root = scene.GetRootGameObjects().FirstOrDefault(o => o.name == MarkerName);
                if (root == null) root = NewObject(MarkerName, null);
                var receipt = GetOrAdd<GalleryFixReceipt>(root);
                Undo.RecordObject(receipt, UndoName); receipt.backupScene = backup;
                var ui = GetOrAdd<GalleryReaderUI>(root); Undo.RecordObject(ui, UndoName); ui.koreanFont = font;
                var interactor = GetOrAdd<GalleryInteractionController>(mover.gameObject);
                Undo.RecordObject(interactor, UndoName);
                interactor.viewCamera = camera; interactor.movement = mover; interactor.reader = ui;
                interactor.playerInput = mover.GetComponents<Behaviour>().FirstOrDefault(b => b != null && b.GetType().Name == "PlayerInput");
                var wing = All<Transform>().FirstOrDefault(t => t.name == "NEW_WING__LibraryGallery");
                float unit = wing != null ? Mathf.Max(1, Mathf.Abs(wing.lossyScale.x), Mathf.Abs(wing.lossyScale.z)) : Mathf.Max(1, body.height * Mathf.Abs(body.transform.lossyScale.y) / 1.8f);
                interactor.reach = unit * 4;
                ui.visitor = interactor;

                // Remove only the superseded interaction component in this scene. The original
                // C# asset and its use in other scenes remain intact; SendMessage cannot double-fire it.
                foreach (var old in mover.GetComponents<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "PlayerInteractor").ToArray())
                    Undo.DestroyObjectImmediate(old);
                int legacy = ConvertLegacyExhibits();
                int frames = BindFrames();
                ConvertScenePortals();
                PrepareViewingCamera(camera, mover.transform);
                CreateMaterials();
                EditorUtility.DisplayProgressBar("기존 전시 씬 수정", "문과 입구 안내물을 연결하고 있습니다.", .65f);
                if (wing != null) AddDoorways(wing, root.transform);
                Physics.SyncTransforms();
                if (receipt.guideBook == null) receipt.guideBook = AddGuideBook(root.transform, mover.transform, camera, body, unit);
                if (receipt.controlsSign == null) receipt.controlsSign = AddControlSign(root.transform, mover.transform, camera, unit);
                receipt.artworkTargets = All<GalleryTarget>().Count(t => t.kind == GalleryTargetKind.Artwork);
                receipt.doorGroups = root.GetComponentsInChildren<GalleryDoor>(true).Length;
                report.Add("원화 E키 대상: " + receipt.artworkTargets + " (기존 Exhibit " + legacy + ", 액자 감지 " + frames + ")");
                report.Add("열리는 문 묶음: " + receipt.doorGroups);
                report.Add("상호작용 거리: " + interactor.reach.ToString("0.0") + " world units (현재 씬 배율 반영)");
                report.Add("기존 이동 속도, 플레이어 위치, 벽, 원화, 재질과 조명은 유지했습니다.");
                report.Add("플레이 확인: 문 열기/닫기, 모든 액자의 E키, 책 페이지, 벽 안내, E/Esc 닫기, 이동 복귀.");
                AssetDatabase.SaveAssets();
                EnsureFolder(Folder + "/Reports");
                string reportPath = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Reports/" + scene.name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
                File.WriteAllLines(reportPath, report, new System.Text.UTF8Encoding(false));
                AssetDatabase.ImportAsset(reportPath);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("수정한 씬을 저장할 수 없습니다.");
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeGameObject = root;
                EditorUtility.DisplayDialog("기존 씬 적용 완료", "현재 씬에 상호작용을 추가했습니다.\n\n액자: " + receipt.artworkTargets + "개\n문: " + receipt.doorGroups + "곳\n입구 안내책 + 한글 조작 안내\n\nPlay 후 E키로 확인해 주세요.\n\n백업: " + backup, "확인");
            }
            catch (Exception exception)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("적용 중단", "적용 중 오류가 발생해 씬 변경을 되돌렸습니다.\n백업: " + backup + "\n\n" + exception.Message, "확인");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static int ConvertLegacyExhibits()
        {
            int count = 0;
            foreach (var old in All<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "Exhibit").ToArray())
            {
                var serialized = new SerializedObject(old);
                var panel = serialized.FindProperty("panel")?.objectReferenceValue as GameObject;
                var prompt = serialized.FindProperty("prompt")?.objectReferenceValue as GameObject;
                var target = GetOrAdd<GalleryTarget>(old.gameObject);
                Undo.RecordObject(target, UndoName); target.kind = GalleryTargetKind.Artwork;
                if (target.title == "작품") target.title = "원화 " + (++count).ToString("00"); else count++;
                if (panel != null)
                {
                    var images = new List<Texture>(); var uvs = new List<Rect>();
                    foreach (var raw in panel.GetComponentsInChildren<RawImage>(true))
                        AddImage(images, uvs, raw.texture, raw.uvRect);
                    foreach (var image in panel.GetComponentsInChildren<Image>(true))
                        if (image.sprite != null) AddImage(images, uvs, image.sprite.texture, SpriteUV(image.sprite));
                    if (target.images.Length == 0 && images.Count > 0) { target.images = images.ToArray(); target.imageUVs = uvs.ToArray(); }
                    if (string.IsNullOrWhiteSpace(target.description))
                    {
                        var descriptions = panel.GetComponentsInChildren<Text>(true).Select(t => t.text).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                        foreach (var tmp in panel.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b != null && b.GetType().Name.Contains("TextMeshPro")))
                        {
                            var textProperty = new SerializedObject(tmp).FindProperty("m_text");
                            if (textProperty != null && !string.IsNullOrWhiteSpace(textProperty.stringValue)) descriptions.Add(textProperty.stringValue);
                        }
                        target.description = descriptions.Count > 0 ? string.Join("\n\n", descriptions) : "캐릭터 원화 포트폴리오\n\nE 또는 Esc를 누르면 관람으로 돌아갑니다.";
                    }
                    target.legacyPanel = panel; Undo.RecordObject(panel, UndoName); panel.SetActive(false);
                }
                if (prompt != null) { Undo.RecordObject(prompt, UndoName); prompt.SetActive(false); }
                EnsureProxy(target, true);
            }
            return count;
        }

        private static int BindFrames()
        {
            int count = 0;
            var candidates = All<Transform>().Where(t =>
                t.name.Contains("__ArtworkReplaceMe") || Regex.IsMatch(t.name, "^Frame_\\d+_") ||
                t.name == "Sheet_16x9").OrderBy(Depth).ToArray();
            foreach (var candidate in candidates)
            {
                if (candidate.GetComponentInParent<GalleryTarget>() != null) continue;
                var renderers = candidate.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                { report.Add("비어 있는 액자 그룹 유지: " + HierarchyPath(candidate)); continue; }
                var target = GetOrAdd<GalleryTarget>(candidate.gameObject);
                Undo.RecordObject(target, UndoName); target.kind = GalleryTargetKind.Artwork;
                target.title = "원화 · " + (count + 1).ToString("00");
                target.description = "캐릭터 원화와 설정 작업을 감상하세요.\n\nE 또는 Esc로 돌아갑니다.";
                var images = new List<Texture>(); var uvs = new List<Rect>();
                foreach (var renderer in renderers.OrderByDescending(r => PictureScore(r.name)))
                {
                    if (PictureScore(renderer.name) < 1) continue;
                    var spriteRenderer = renderer as SpriteRenderer;
                    if (spriteRenderer != null && spriteRenderer.sprite != null)
                        AddImage(images, uvs, spriteRenderer.sprite.texture, SpriteUV(spriteRenderer.sprite));
                    foreach (var mat in renderer.sharedMaterials)
                    {
                        if (mat == null) continue;
                        string property = mat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                        if (!mat.HasProperty(property)) continue;
                        var tex = mat.GetTexture(property);
                        var offset = mat.GetTextureOffset(property); var scale = mat.GetTextureScale(property);
                        AddImage(images, uvs, tex, new Rect(offset, scale));
                    }
                }
                target.images = images.ToArray(); target.imageUVs = uvs.ToArray();
                if (images.Count == 0)
                    target.description = "이 액자의 작품은 전시 준비 중입니다.\n\nE 또는 Esc를 눌러 관람으로 돌아가세요.";
                EnsureProxy(target, false); count++;
                report.Add("액자 등록: " + HierarchyPath(candidate) + " / 이미지 " + images.Count);
            }
            return count;
        }

        private static void ConvertScenePortals()
        {
            foreach (var old in All<MonoBehaviour>().Where(b => b != null && b.GetType().Name == "SceneZone").ToArray())
            {
                var data = new SerializedObject(old); var destination = data.FindProperty("sceneName")?.stringValue;
                if (string.IsNullOrWhiteSpace(destination)) continue;
                var target = GetOrAdd<GalleryTarget>(old.gameObject); Undo.RecordObject(target, UndoName);
                target.kind = GalleryTargetKind.ScenePortal; target.title = "다음 공간으로 이동"; target.destinationScene = destination;
                var prompt = data.FindProperty("prompt")?.objectReferenceValue as GameObject;
                if (prompt != null) { Undo.RecordObject(prompt, UndoName); prompt.SetActive(false); }
                Undo.RecordObject(old, UndoName); old.enabled = false;
                var visible = old.GetComponent<MeshRenderer>();
                if (visible != null) { Undo.RecordObject(visible, UndoName); visible.enabled = false; }
                report.Add("기존 이동 구역의 E 입력을 통합: " + HierarchyPath(old.transform));
            }
        }

        private static void PrepareViewingCamera(Camera view, Transform player)
        {
            Undo.RecordObject(view, UndoName); view.enabled = true;
            foreach (var camera in All<Camera>())
            {
                if (camera == view || camera.targetTexture != null || camera.transform.IsChildOf(player) || !camera.enabled) continue;
                Undo.RecordObject(camera, UndoName); camera.enabled = false;
                var audio = camera.GetComponent<AudioListener>();
                if (audio != null) { Undo.RecordObject(audio, UndoName); audio.enabled = false; }
                report.Add("플레이어 시점과 겹치는 일반 카메라 비활성화: " + HierarchyPath(camera.transform));
            }
        }

        private static void AddDoorways(Transform wing, Transform additions)
        {
            var transforms = wing.GetComponentsInChildren<Transform>(true);
            var north = transforms.Where(t => t.name.StartsWith("LeftDoor_North_Pillar", StringComparison.Ordinal)).ToArray();
            var south = transforms.Where(t => t.name.StartsWith("LeftDoor_South_Pillar", StringComparison.Ordinal)).ToArray();
            foreach (int sign in new[] { -1, 1 })
            {
                string name = sign < 0 ? "Door_LeftGallery" : "Door_RightGallery";
                if (additions.Find(name) != null) continue;
                var a = north.OrderBy(t => Vector3.Distance(wing.InverseTransformPoint(t.position), new Vector3(sign * 2, 1.7f, -4.5f))).FirstOrDefault();
                var b = south.OrderBy(t => Vector3.Distance(wing.InverseTransformPoint(t.position), new Vector3(sign * 2, 1.7f, -7.5f))).FirstOrDefault();
                if (a == null || b == null) continue;
                Vector3 la = wing.InverseTransformPoint(a.position), lb = wing.InverseTransformPoint(b.position);
                if (Mathf.Sign(la.x) != sign || Mathf.Sign(lb.x) != sign || Mathf.Abs(la.z + 4.5f) > 1 || Mathf.Abs(lb.z + 7.5f) > 1) continue;
                la.y = lb.y = .07f;
                Vector3 axis = (wing.TransformPoint(lb) - wing.TransformPoint(la)).normalized;
                float clearance = Mathf.Abs(wing.lossyScale.z) * .24f;
                Vector3 left = wing.TransformPoint(la) + axis * clearance;
                Vector3 right = wing.TransformPoint(lb) - axis * clearance;
                CreateDoubleDoor(name, additions, left, right, wing.up, 3.05f * Mathf.Abs(wing.lossyScale.y), .09f * Mathf.Abs(wing.lossyScale.x));
            }
            // The original-room connection already has matching jambs; add leaves inside it.
            if (additions.Find("Door_EntryPassage") == null)
            {
                var left = transforms.FirstOrDefault(t => t.name == "OldConnection_Left_Pillar");
                var right = transforms.FirstOrDefault(t => t.name == "OldConnection_Right_Pillar");
                if (left != null && right != null)
                {
                    var a = wing.InverseTransformPoint(left.position); var b = wing.InverseTransformPoint(right.position);
                    a.y = b.y = .07f; a.x += .25f; b.x -= .25f;
                    CreateDoubleDoor("Door_EntryPassage", additions, wing.TransformPoint(a), wing.TransformPoint(b), wing.up,
                        3.05f * Mathf.Abs(wing.lossyScale.y), .09f * Mathf.Abs(wing.lossyScale.z));
                }
            }
        }

        private static void CreateDoubleDoor(string name, Transform parent, Vector3 left, Vector3 right, Vector3 up, float height, float thickness)
        {
            Vector3 along = (right - left).normalized;
            var root = NewObject(name, parent); root.transform.position = (left + right) / 2;
            root.transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, up), up);
            var door = Undo.AddComponent<GalleryDoor>(root); door.hinges = new Transform[2]; door.bodies = new Rigidbody[2];
            door.leaves = new BoxCollider[2]; door.swingDirections = new[] { 1f, -1f };
            float width = Vector3.Distance(left, right), gap = width * .004f;
            for (int i = 0; i < 2; i++)
            {
                int direction = i == 0 ? 1 : -1;
                var hinge = NewObject(i == 0 ? "Left hinge" : "Right hinge", root.transform);
                hinge.transform.position = i == 0 ? left : right;
                hinge.transform.rotation = root.transform.rotation;
                door.hinges[i] = hinge.transform;
                var body = Undo.AddComponent<Rigidbody>(hinge); body.isKinematic = true; body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                door.bodies[i] = body;
                var leaf = Box("Door leaf", hinge.transform, new Vector3(direction * (width / 4 - gap / 2), height / 2, 0), new Vector3(width / 2 - gap, height, thickness), wood, true);
                door.leaves[i] = leaf.GetComponent<BoxCollider>();
                foreach (int face in new[] { -1, 1 })
                {
                    Box("Inset panel", hinge.transform, new Vector3(direction * width / 4, height * .54f, face * thickness * .59f),
                        new Vector3(width * .35f, height * .72f, thickness * .25f), wood, false);
                    Box("Brass trim", hinge.transform, new Vector3(direction * width / 4, height * .14f, face * thickness * .78f),
                        new Vector3(width * .39f, height * .018f, thickness * .09f), brass, false);
                    Box("Door handle", hinge.transform, new Vector3(direction * width * .43f, height * .46f, face * thickness * 1.2f),
                        new Vector3(thickness * .45f, height * .055f, thickness * .55f), brass, false);
                }
            }
            var target = Undo.AddComponent<GalleryTarget>(root); target.kind = GalleryTargetKind.Door; target.title = "전시실 문"; target.door = door;
            // Rotating hinges live under a world-scale-one root, avoiding the existing anchor's non-uniform scale.
            report.Add("문 추가: " + name + " / 폭 " + width.ToString("0.0") + " / 높이 " + height.ToString("0.0"));
        }

        private static Transform AddGuideBook(Transform parent, Transform player, Camera camera, CharacterController body, float unit)
        {
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 candidate = player.position + forward * unit * 1.5f + right * unit * 1.1f;
            float floor = FindFloor(candidate, camera.transform.position.y, unit, player, body.bounds.min.y);
            var root = NewObject("Entry_GuideBook", parent); root.transform.position = new Vector3(candidate.x, floor, candidate.z);
            root.transform.rotation = Quaternion.LookRotation(forward);
            Box("Lectern foot", root.transform, new Vector3(0, .09f, 0) * unit, new Vector3(.8f, .18f, .7f) * unit, wood, true);
            Box("Lectern pedestal", root.transform, new Vector3(0, .65f, 0) * unit, new Vector3(.38f, 1.12f, .35f) * unit, wood, true);
            Box("Lectern top", root.transform, new Vector3(0, 1.25f, 0) * unit, new Vector3(1.25f, .12f, .78f) * unit, wood, true);
            Box("Open book cover", root.transform, new Vector3(0, 1.34f, 0) * unit, new Vector3(1.05f, .045f, .66f) * unit, brass, false);
            Box("Left page", root.transform, new Vector3(-.26f, 1.373f, 0) * unit, new Vector3(.49f, .025f, .61f) * unit, paper, false);
            Box("Right page", root.transform, new Vector3(.26f, 1.373f, 0) * unit, new Vector3(.49f, .025f, .61f) * unit, paper, false);
            WorldText(root.transform, "전시 안내\n\nE 키로 읽기", new Vector3(0, 1.39f, 0) * unit, Quaternion.Euler(90, 0, 0), new Vector2(.95f, .53f) * unit, new Color(.16f, .10f, .12f), 55);
            var target = Undo.AddComponent<GalleryTarget>(root); target.kind = GalleryTargetKind.Readable; target.title = "전시 안내책";
            target.pages = new[] {
                "원화 포트폴리오 전시에 오신 것을 환영합니다.\n\n캐릭터의 모습과 표정, 의상, 설정과 제작 과정을 담은 작업을 전시했습니다.\n\n문을 바라보고 E키를 눌러 전시 공간으로 들어가세요. 마음에 드는 액자에 가까이 다가가 E키를 누르면 작품을 크게 감상할 수 있습니다.",
                "관람 안내\n\n입장 공간에서 출발해 중앙 복도를 따라 이동하면 좌우 전시실과 넓은 전시 공간으로 이어집니다.\n\n각 작품을 화면 중앙에 두면 E키 안내가 표시됩니다. 감상 중에는 이동과 시점 회전이 잠시 멈춥니다.\n\nE 또는 Esc를 누르면 다시 전시실을 둘러볼 수 있습니다.",
                "조작 안내\n\nW A S D  —  이동\n마우스  —  둘러보기\nE  —  문 열기·닫기 / 작품 감상 / 안내 읽기\nE 또는 Esc  —  감상 창 닫기\n← →  —  이전·다음 페이지\nF1  —  조작 안내\n\n벽면 안내판에서도 조작키를 확인할 수 있습니다."
            };
            EnsureProxy(target, false); return root.transform;
        }

        private static Transform AddControlSign(Transform parent, Transform player, Camera camera, float unit)
        {
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            RaycastHit? wall = null;
            foreach (var direction in new[] { right, -right })
            {
                var candidates = Physics.RaycastAll(camera.transform.position, direction, unit * 12, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
                foreach (var hit in candidates)
                {
                    if (hit.collider.transform.IsChildOf(player) || hit.collider.transform.IsChildOf(parent)) continue;
                    if (hit.collider.gameObject.scene != scene) continue;
                    if (Mathf.Abs(hit.normal.y) > .2f || hit.collider.GetComponentInParent<GalleryTarget>() != null) continue;
                    Bounds bounds = hit.collider.bounds;
                    if (bounds.size.y < unit * 2 || Mathf.Max(bounds.size.x, bounds.size.z) < unit * 2) continue;
                    wall = hit; break;
                }
                if (wall.HasValue) break;
            }
            if (!wall.HasValue)
            { report.Add("벽면 안내판 배치 보류: 입장 지점 옆의 벽을 찾지 못했습니다. 벽을 선택하고 Place Controls On Selected Wall 메뉴를 사용하세요."); return null; }
            var surface = wall.Value;
            return CreateControlSign(parent, surface.point, surface.normal, unit);
        }

        private static Transform CreateControlSign(Transform parent, Vector3 point, Vector3 normal, float unit)
        {
            var root = NewObject("Entry_WallControls", parent);
            root.transform.position = point + normal * unit * .045f;
            root.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up);
            Box("Controls board", root.transform, Vector3.zero, new Vector3(2.2f, 1.65f, .06f) * unit, wood, false);
            Box("Header brass line", root.transform, new Vector3(0, .64f, -.04f) * unit, new Vector3(1.96f, .025f, .01f) * unit, brass, false);
            string controls = "관람 조작 안내\n\nW A S D   이동\n마우스   둘러보기\nE   열기 · 감상 · 읽기\nE / Esc   감상 닫기\nF1   도움말";
            WorldText(root.transform, controls, new Vector3(0, 0, -.05f) * unit, Quaternion.identity, new Vector2(1.95f, 1.45f) * unit, new Color(.94f, .86f, .69f), 48);
            var target = Undo.AddComponent<GalleryTarget>(root); target.kind = GalleryTargetKind.Readable; target.title = "조작 안내판";
            target.description = controls + "\n\n대상에 가까이 다가가 화면 중앙에 두세요.\n[E] 안내가 나타나면 상호작용할 수 있습니다.";
            EnsureProxy(target, false); return root.transform;
        }

        [MenuItem("Tools/Portfolio Gallery/Interactions/Place Controls On Selected Wall", priority = 102)]
        public static void PlaceControlsOnWall()
        {
            var selected = Selection.activeGameObject;
            if (selected == null || EditorApplication.isPlaying) return;
            scene = selected.scene;
            if (!scene.IsValid()) return;
            var wall = selected.GetComponent<Collider>();
            var visitor = All<GalleryInteractionController>().FirstOrDefault();
            var root = scene.GetRootGameObjects().FirstOrDefault(o => o.name == MarkerName);
            font = FindKoreanFont();
            if (wall == null || visitor == null || visitor.viewCamera == null || root == null || font == null)
            { EditorUtility.DisplayDialog("벽 안내판", "먼저 Apply to Current Scene을 실행한 뒤 Collider가 있는 벽을 선택해 주세요.", "확인"); return; }
            var receipt = root.GetComponent<GalleryFixReceipt>();
            float unit = visitor.reach / 4;
            Physics.SyncTransforms();
            Vector3 point = wall.ClosestPoint(visitor.viewCamera.transform.position);
            Vector3 normal = Vector3.ProjectOnPlane(visitor.viewCamera.transform.position - point, Vector3.up).normalized;
            if (normal.sqrMagnitude < .01f) return;
            point.y = Mathf.Clamp(visitor.viewCamera.transform.position.y, wall.bounds.min.y + unit, wall.bounds.max.y - unit);
            if (receipt.controlsSign == null)
            { CreateMaterials(); Undo.RecordObject(receipt, UndoName); receipt.controlsSign = CreateControlSign(root.transform, point, normal, unit); }
            else
            {
                Undo.RecordObject(receipt.controlsSign, UndoName);
                receipt.controlsSign.SetPositionAndRotation(point + normal * unit * .045f, Quaternion.LookRotation(-normal, Vector3.up));
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Tools/Portfolio Gallery/Interactions/Make Selected Frame Interactable", priority = 101)]
        public static void BindSelectedFrame()
        {
            if (Selection.activeGameObject == null || EditorApplication.isPlaying) return;
            scene = Selection.activeGameObject.scene;
            if (!scene.IsValid()) return;
            var target = GetOrAdd<GalleryTarget>(Selection.activeGameObject); Undo.RecordObject(target, UndoName);
            target.kind = GalleryTargetKind.Artwork;
            var textures = new List<Texture>(); var uvs = new List<Rect>();
            foreach (var renderer in Selection.activeGameObject.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null) AddImage(textures, uvs, material.mainTexture, new Rect(material.mainTextureOffset, material.mainTextureScale));
            if (target.images.Length == 0) { target.images = textures.ToArray(); target.imageUVs = uvs.ToArray(); }
            EnsureProxy(target, false); EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void EnsureProxy(GalleryTarget target, bool reuseCollider)
        {
            if (target.transform.Find("InteractionHitbox") != null) return;
            if (reuseCollider && target.GetComponentsInChildren<Collider>(true).Any(c => c.enabled)) return;
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var bounds = new Bounds(); bool initialized = false;
            foreach (var renderer in renderers)
            {
                Bounds world = renderer.bounds;
                for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = target.transform.InverseTransformPoint(world.center + Vector3.Scale(world.extents, new Vector3(x, y, z)));
                    if (!initialized) { bounds = new Bounds(corner, Vector3.zero); initialized = true; } else bounds.Encapsulate(corner);
                }
            }
            if (!initialized) return;
            var proxy = NewObject("InteractionHitbox", target.transform);
            var collider = Undo.AddComponent<BoxCollider>(proxy); collider.isTrigger = true; collider.center = bounds.center;
            Vector3 size = bounds.size;
            collider.size = new Vector3(Mathf.Max(.05f, size.x), Mathf.Max(.05f, size.y), Mathf.Max(.05f, size.z)) * 1.012f;
        }
        private static float FindFloor(Vector3 position, float eyeY, float unit, Transform player, float fallback)
        {
            var ray = new Ray(new Vector3(position.x, eyeY + unit * 3, position.z), Vector3.down);
            foreach (var hit in Physics.RaycastAll(ray, unit * 15, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (hit.collider.gameObject.scene == scene && !hit.collider.transform.IsChildOf(player) && hit.normal.y > .8f) return hit.point.y;
            return fallback;
        }
        private static void CreateMaterials()
        {
            EnsureFolder(Folder + "/GeneratedMaterials");
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            var shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) throw new InvalidOperationException("사용할 Lit 셰이더가 없습니다.");
            wood = Material("DarkWood", shader, new Color(.12f, .07f, .065f), 0);
            brass = Material("AntiqueBrass", shader, new Color(.64f, .43f, .18f), .45f);
            paper = Material("IvoryPaper", shader, new Color(.86f, .79f, .61f), 0);
        }
        private static Material Material(string name, Shader shader, Color color, float metal)
        {
            string path = Folder + "/GeneratedMaterials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing != null) return existing;
            var result = new Material(shader) { name = name };
            if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor", color);
            if (result.HasProperty("_Color")) result.SetColor("_Color", color);
            if (result.HasProperty("_Metallic")) result.SetFloat("_Metallic", metal);
            AssetDatabase.CreateAsset(result, path); return result;
        }
        private static Font FindKoreanFont()
        {
            foreach (var path in new[] { "Assets/TextMesh Pro/Fonts/NEXONLv1GothicRegular.ttf", "Assets/TextMesh Pro/Fonts/Galmuri14.ttf" })
            { var font = AssetDatabase.LoadAssetAtPath<Font>(path); if (font != null) return font; }
            foreach (var guid in AssetDatabase.FindAssets("t:Font"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Regex.IsMatch(path, "NotoSansKR|NotoSansCJK|Nanum|Galmuri|NEXONLv1Gothic", RegexOptions.IgnoreCase))
                    return AssetDatabase.LoadAssetAtPath<Font>(path);
            }
            return null;
        }
        private static void WorldText(Transform parent, string value, Vector3 position, Quaternion rotation, Vector2 size, Color color, int fontSize)
        {
            var obj = new GameObject("Readable lettering", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(obj, UndoName); obj.transform.SetParent(parent, false);
            var canvas = Undo.AddComponent<Canvas>(obj); canvas.renderMode = RenderMode.WorldSpace;
            var rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1000, 1000 * size.y / size.x);
            rect.localPosition = position; rect.localRotation = rotation; rect.localScale = Vector3.one * (size.x / 1000);
            var label = new GameObject("Text", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(label, UndoName); label.transform.SetParent(obj.transform, false);
            var text = Undo.AddComponent<Text>(label);
            text.font = font; text.fontSize = fontSize; text.text = value; text.color = color;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool solid)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            Undo.RegisterCreatedObjectUndo(obj, UndoName); obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Undo.DestroyObjectImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        private static GameObject NewObject(string name, Transform parent)
        {
            var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, UndoName);
            if (parent != null) obj.transform.SetParent(parent, false); else SceneManager.MoveGameObjectToScene(obj, scene);
            return obj;
        }
        private static T GetOrAdd<T>(GameObject obj) where T : Component
        { return obj.GetComponent<T>() ?? Undo.AddComponent<T>(obj); }
        private static IEnumerable<T> All<T>() where T : Component
        { return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)); }
        private static int Depth(Transform t) { int value = 0; while (t.parent != null) { value++; t = t.parent; } return value; }
        private static string HierarchyPath(Transform t)
        { return t.parent == null ? t.name : HierarchyPath(t.parent) + "/" + t.name; }
        private static int PictureScore(string name)
        {
            if (name == "Sheet_16x9") return 10;
            if (name.Contains("Artwork_Placeholder")) return 9;
            if (Regex.IsMatch(name, "Artwork|Picture|Image|Illustration|Painting|원화", RegexOptions.IgnoreCase)) return 5;
            return 0;
        }
        private static Rect SpriteUV(Sprite sprite)
        { var r = sprite.rect; return new Rect(r.x / sprite.texture.width, r.y / sprite.texture.height, r.width / sprite.texture.width, r.height / sprite.texture.height); }
        private static void AddImage(List<Texture> textures, List<Rect> uvs, Texture texture, Rect uv)
        {
            if (texture == null || texture.width < 8 || texture.height < 8) return;
            for (int i = 0; i < textures.Count; i++) if (textures[i] == texture && uvs[i] == uv) return;
            textures.Add(texture); uvs.Add(uv);
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
