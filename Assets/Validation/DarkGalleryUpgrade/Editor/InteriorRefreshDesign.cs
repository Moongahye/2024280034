using System;
using System.Collections.Generic;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkGalleryUpgrade.Editor
{
    internal static class InteriorRefreshDesign
    {
        internal static void Build(Scene scene, Transform root, Transform wing, DarkArt a, float unit, GalleryTarget[] artworks, Camera camera)
        {
            var plaster = a.Solid("Warm grey plaster", "#B9B3A7", 0, .2f);
            var paper = a.Solid("Archival ivory", "#CDC5B2", 0, .28f);
            var shell = a.Group("01_Visible_interior", root).transform;
            shell.SetPositionAndRotation(wing.position, wing.rotation); shell.localScale = wing.lossyScale;
            var ceilings = a.Group("Ceilings__HideWhileEditing", shell).transform;
            a.Box("Main hall plaster vault", ceilings, new Vector3(0, 4.32f, -14.5f), new Vector3(22, .12f, 9), plaster);
            a.Box("West plaster vault", ceilings, new Vector3(-6.5f, 4.32f, -6), new Vector3(9, .12f, 8), plaster);
            a.Box("East plaster vault", ceilings, new Vector3(6.5f, 4.32f, -6), new Vector3(9, .12f, 8), plaster);
            a.Box("Passage plaster vault", ceilings, new Vector3(0, 4.32f, -5), new Vector3(4, .12f, 10), plaster);
            foreach (float z in new[] { -10.18f, -14.45f, -18.8f })
                a.Box("Walnut ceiling rib", ceilings, new Vector3(0, 4.14f, z), new Vector3(21.7f, .22f, .16f), a.wood);
            foreach (int side in new[] { -1, 1 })
            {
                a.Box("Side room cornice", shell, new Vector3(side * 10.83f, 3.94f, -6), new Vector3(.13f, .15f, 7.7f), a.brass);
                a.Box("Main hall cornice", shell, new Vector3(side * 10.83f, 3.94f, -14.5f), new Vector3(.13f, .15f, 8.7f), a.brass);
            }
            a.Box("Rear picture rail", shell, new Vector3(0, 3.94f, -18.82f), new Vector3(21.6f, .10f, .12f), a.brass);
            // Light fixtures stay above the walking route and preserve every existing doorway.
            foreach (var p in new[] { new Vector3(-5.8f, 3.7f, -14), new Vector3(5.8f, 3.7f, -14),
                new Vector3(-6.5f, 3.7f, -6), new Vector3(6.5f, 3.7f, -6), new Vector3(0, 3.7f, -5), new Vector3(0, 3.7f, 3.6f) })
            {
                a.Box("Suspended brass light", shell, p + Vector3.up * .13f, new Vector3(.75f, .12f, .32f), a.brass);
                a.Box("Frosted diffuser", shell, p, new Vector3(.66f, .06f, .25f), paper);
                a.Light("Warm room fill", shell, p - Vector3.up * .12f, DarkArt.Hex("#FFF0D9"), 9, .85f * unit * unit);
            }
            var exhibits = a.Group("02_Themed_interactions", root).transform;
            var records = artworks.Select(t => t.GetComponent<GalleryArtworkRecord>()).Where(r => r != null && !r.stableId.Contains(":illustration:")).ToArray();
            var themes = new[] { "Jiangshi", "Priest", "Demon", "Agent", "Nun", "Marine", "Maid", "Rat" };
            var extraBounds = artworks.Where(t => t.GetComponent<GalleryArtworkRecord>().stableId.Contains(":illustration:")).Select(t => DarkArt.BoundsOf(t.gameObject)).ToArray();
            foreach (string theme in themes)
            {
                var candidates = records.Where(r => r.theme == theme).OrderBy(r => r.displayTitle.Contains("설정") || r.displayTitle.Contains("제작") ? 1 : 0).ToArray();
                if (candidates.Length == 0) throw new InvalidOperationException("캐릭터 작품 연결이 없습니다: " + theme);
                Exhibit(candidates[0], exhibits, wing, a, unit, paper, extraBounds);
            }
            // Original setting/process frames get the same neutral picture lighting without duplicate prop clusters.
            foreach (var record in records.Where(r => r.displayTitle.Contains("설정") || r.displayTitle.Contains("제작")))
                PictureLight(record, exhibits, wing, a, unit);
            Lighting(scene, root, a, camera, unit);
        }
        private static Transform Anchor(GalleryArtworkRecord record, Transform parent, Transform wing, DarkArt a, float unit, out Bounds bounds)
        {
            bounds = DarkArt.BoundsOf(record.gameObject);
            Vector3 local = wing.InverseTransformPoint(bounds.center), normal;
            if (local.z < -16.8f) normal = Vector3.forward;
            else if (local.z > 0 || Mathf.Abs(local.x) > 9.5f) normal = local.x < 0 ? Vector3.right : Vector3.left;
            else if (local.z > -3.4f) normal = Vector3.back;
            else normal = new Vector3(-Mathf.Sign(local.x), 0, 0);
            var g = a.Group(record.theme + " exhibit setting", parent).transform;
            g.SetPositionAndRotation(new Vector3(bounds.center.x, wing.position.y + .03f, bounds.center.z), Quaternion.LookRotation(wing.TransformDirection(normal)));
            g.localScale = Vector3.one * unit; return g;
        }
        private static void PictureLight(GalleryArtworkRecord record, Transform parent, Transform wing, DarkArt a, float unit)
        {
            var g = Anchor(record, parent, wing, a, unit, out var bounds);
            float y = Mathf.Max(1.6f, (bounds.center.y - wing.position.y) / unit);
            a.Light("Neutral picture wash", g, new Vector3(0, y + 1, 2.1f), DarkArt.Hex("#FFF9EF"), 7, 1.7f * unit * unit, new Vector3(0, y, 0));
        }
        private static void Exhibit(GalleryArtworkRecord record, Transform parent, Transform wing, DarkArt a, float unit, Material paper, Bounds[] extras)
        {
            var g = Anchor(record, parent, wing, a, unit, out var bounds);
            Vector3 tangent = g.right;
            float half = Mathf.Clamp((Mathf.Abs(tangent.x) * bounds.extents.x + Mathf.Abs(tangent.z) * bounds.extents.z) / unit, .8f, 3.5f);
            float y = Mathf.Max(1.6f, (bounds.center.y - wing.position.y) / unit);
            a.Light("Neutral picture wash", g, new Vector3(0, y + 1, 2.1f), DarkArt.Hex("#FFF9EF"), 7, 1.7f * unit * unit, new Vector3(0, y, 0));
            Vector3 position = ChoosePosition(g, wing, unit, half, extras);
            var station = a.Group("E prop " + record.theme, g, position).transform;
            var target = station.gameObject.AddComponent<GalleryTarget>(); target.kind = GalleryTargetKind.Readable;
            var control = station.gameObject.AddComponent<GalleryExhibitControl>();
            var lights = new List<Light>(); var effects = new List<ParticleSystem>();
            Color accent = Color.white; string label; float top = 1.2f;
            switch (record.theme)
            {
                case "Jiangshi":
                    label = "부적 등"; accent = DarkArt.Hex("#E5B77F");
                    top = Model(a, DarkArt.Props + "prop_talisman_lantern.prefab", station, Vector3.zero, 1.6f);
                    control.turnOn = "부적 등 켜기"; control.turnOff = "부적 등 끄기";
                    effects.Add(Effect(a, station, "Thin incense", new Vector3(0, 1, 0), new Color(.78f, .74f, .66f, .16f), .6f, .15f, .085f)); break;
                case "Priest":
                    label = "성물함"; accent = DarkArt.Hex("#D8C5A0");
                    top = Model(a, DarkArt.Props + "prop_chain_pedestal.prefab", station, Vector3.zero, 1.04f);
                    Reliquary(a, station, control, new Vector3(0, top + .02f, 0), a.wood, paper);
                    control.turnOn = "성물함 열기"; control.turnOff = "성물함 닫기"; break;
                case "Demon":
                    label = "제단의 불씨"; accent = DarkArt.Hex("#E1A071");
                    top = Model(a, DarkArt.Props + "prop_lilith_gothic_altar.prefab", station, Vector3.zero, 1.15f);
                    control.turnOn = "제단 불씨 밝히기"; control.turnOff = "제단 불씨 끄기";
                    effects.Add(Effect(a, station, "Low embers", new Vector3(0, top - .08f, 0), new Color(1, .42f, .12f, .7f), 3, .035f, .22f)); break;
                case "Agent":
                    label = "보관 서랍"; accent = DarkArt.Hex("#BFCAB7");
                    Drawer(a, station, control, paper);
                    control.turnOn = "자료 서랍 열기"; control.turnOff = "자료 서랍 닫기"; break;
                case "Nun":
                    label = "봉헌등"; accent = DarkArt.Hex("#E4C5A0");
                    top = Model(a, DarkArt.Dungeon + "Candlestick_Floor_01.fbx", station, Vector3.zero, 1.6f);
                    control.turnOn = "봉헌등 켜기"; control.turnOff = "봉헌등 끄기";
                    effects.Add(Effect(a, station, "Small candle glow", new Vector3(0, top, 0), new Color(1, .74f, .35f, .5f), 1.2f, .028f, .05f)); break;
                case "Marine":
                    label = "해양 탐지기"; accent = DarkArt.Hex("#82B8B9");
                    top = Model(a, DarkArt.Decor + "12_MarineSonar.prefab", station, Vector3.zero, 1.15f);
                    var needle = a.Group("Rotating sonar indicator", station, new Vector3(0, top + .03f, 0)).transform;
                    a.Box("Sonar pointer", needle, new Vector3(0, 0, .16f), new Vector3(.025f, .03f, .32f), a.brass).isStatic = false;
                    control.movingPart = needle; control.spinDegreesPerSecond = 32;
                    control.turnOn = "해양 탐지기 작동"; control.turnOff = "해양 탐지기 정지";
                    effects.Add(Effect(a, station, "Water motes", new Vector3(0, top + .05f, 0), new Color(.45f, .78f, .8f, .36f), 1.2f, .035f, .13f)); break;
                case "Rat":
                    label = "배양 장치"; accent = DarkArt.Hex("#85BCC4");
                    a.Box("Laboratory plinth", station, new Vector3(0, .38f, 0), new Vector3(.72f, .76f, .62f), a.iron);
                    top = Model(a, DarkArt.Dungeon + "Glass_Jar_02.fbx", station, new Vector3(0, .78f, 0), .75f);
                    control.turnOn = "배양 장치 작동"; control.turnOff = "배양 장치 정지";
                    effects.Add(Effect(a, station, "Vessel bubbles", new Vector3(0, .88f, 0), new Color(.55f, .9f, .94f, .5f), 3, .023f, .13f)); break;
                default:
                    label = "티 트롤리"; accent = DarkArt.Hex("#D5C9B9");
                    top = Model(a, DarkArt.Decor + "13_MaidTeaCart.prefab", station, Vector3.zero, .94f);
                    Reliquary(a, station, control, new Vector3(0, top + .02f, 0), a.brass, paper);
                    control.turnOn = "트롤리 덮개 열기"; control.turnOff = "트롤리 덮개 닫기"; break;
            }
            target.title = label;
            // A restrained accent belongs to the prop, never to the artwork surface.
            var glow = a.Light("Interactive practical glow", station, new Vector3(0, 1.22f, .18f), accent, 1.8f, .28f * unit * unit);
            glow.enabled = false; lights.Add(glow); control.lights = lights.ToArray(); control.effects = effects.ToArray();
            a.Box("Display foot", station, new Vector3(0, .025f, 0), new Vector3(.9f, .05f, .78f), a.wood);
            a.Sign("Small prop caption", station, new Vector3(0, .18f, .43f), 0, new Vector2(.88f, .17f), label);
            var hit = station.gameObject.AddComponent<BoxCollider>(); hit.isTrigger = true; hit.center = new Vector3(0, .82f, .1f); hit.size = new Vector3(.92f, 1.65f, .85f);
            // The physical base stops walking through the prop without blocking the route or ray to artwork.
            var baseCollider = a.Group("Prop base collision", station, new Vector3(0, .38f, 0)).AddComponent<BoxCollider>();
            baseCollider.size = new Vector3(.7f, .76f, .55f);
        }
        private static float Model(DarkArt a, string path, Transform station, Vector3 feet, float height)
        {
            var prop = a.Model(path, "Original collection prop", station, feet, height);
            Bounds b = DarkArt.BoundsOf(prop);
            float width = Mathf.Max(b.size.x, b.size.z) / station.lossyScale.x;
            if (width > .82f) prop.transform.localScale *= .82f / width;
            // Recenter after width normalization, retaining the requested floor/tabletop placement.
            b = DarkArt.BoundsOf(prop); prop.transform.position += station.TransformPoint(feet) - new Vector3(b.center.x, b.min.y, b.center.z);
            return feet.y + b.size.y / Mathf.Abs(station.lossyScale.y);
        }
        private static void Reliquary(DarkArt a, Transform parent, GalleryExhibitControl control, Vector3 pos, Material outer, Material inner)
        {
            var box = a.Group("Hinged display box", parent, pos).transform;
            a.Box("Bottom", box, Vector3.zero, new Vector3(.56f, .05f, .38f), outer);
            foreach (int side in new[] { -1, 1 })
            {
                a.Box("Box side", box, new Vector3(side * .265f, .09f, 0), new Vector3(.03f, .18f, .38f), outer);
                a.Box("Box end", box, new Vector3(0, .09f, side * .175f), new Vector3(.5f, .18f, .03f), outer);
            }
            a.Box("Linen lining", box, new Vector3(0, .036f, 0), new Vector3(.46f, .025f, .27f), inner);
            a.Box("Brass keepsake", box, new Vector3(.03f, .067f, 0), new Vector3(.13f, .045f, .08f), a.brass);
            var hinge = a.Group("Lid hinge", box, new Vector3(0, .19f, -.19f)).transform;
            a.Box("Moving lid", hinge, new Vector3(0, 0, .19f), new Vector3(.57f, .045f, .4f), outer).isStatic = false;
            control.movingPart = hinge; control.openEuler = new Vector3(-100, 0, 0);
        }
        private static void Drawer(DarkArt a, Transform parent, GalleryExhibitControl control, Material paper)
        {
            a.Box("Cabinet back", parent, new Vector3(0, .5f, -.26f), new Vector3(.76f, 1, .04f), a.iron);
            foreach (int side in new[] { -1, 1 }) a.Box("Cabinet side", parent, new Vector3(side * .36f, .5f, 0), new Vector3(.04f, 1, .56f), a.iron);
            a.Box("Cabinet top", parent, new Vector3(0, 1, 0), new Vector3(.78f, .045f, .58f), a.wood);
            a.Box("Lower cabinet", parent, new Vector3(0, .32f, 0), new Vector3(.68f, .61f, .5f), a.iron);
            var drawer = a.Group("Sliding file drawer", parent, new Vector3(0, .7f, 0)).transform;
            a.Box("Drawer tray", drawer, Vector3.zero, new Vector3(.62f, .03f, .48f), a.wood).isStatic = false;
            a.Box("Drawer face", drawer, new Vector3(0, .1f, .27f), new Vector3(.68f, .22f, .04f), a.iron).isStatic = false;
            a.Box("Drawer handle", drawer, new Vector3(0, .1f, .31f), new Vector3(.18f, .025f, .035f), a.brass).isStatic = false;
            for (int i = 0; i < 4; i++)
                a.Box("Archive paper", drawer, new Vector3(i * .007f, .026f + i * .008f, 0), new Vector3(.4f, .007f, .3f), paper).isStatic = false;
            control.movingPart = drawer; control.openOffset = new Vector3(0, 0, .36f);
        }
        private static ParticleSystem Effect(DarkArt a, Transform parent, string name, Vector3 position, Color color, float rate, float size, float drift)
        {
            a.Vfx(name, parent, position, new Vector3(.16f, .06f, .12f), color, rate, 3, size, drift);
            var effect = parent.Find(name).GetComponent<ParticleSystem>();
            var main = effect.main; main.playOnAwake = false; effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return effect;
        }
        private static Vector3 ChoosePosition(Transform anchor, Transform wing, float unit, float half, Bounds[] extras)
        {
            var positions = new[] { new Vector3(-half - .5f, .04f, 1), new Vector3(half + .5f, .04f, 1),
                new Vector3(-half * .6f, .04f, 1.6f), new Vector3(half * .6f, .04f, 1.6f) };
            foreach (var p in positions)
            {
                Vector3 world = anchor.TransformPoint(p), local = wing.InverseTransformPoint(world);
                if (local.x < -10.3f || local.x > 10.3f || local.z < -18.25f || local.z > 6.1f) continue;
                if (local.z > -10.5f && local.z < -.5f && Mathf.Abs(local.x) < 2.9f) continue;
                if (local.z > 0 && Mathf.Abs(local.x) > 4.8f) continue;
                // Leave both side-door swing areas and passage junction unobstructed.
                if (local.z > -8.2f && local.z < -3.8f && Mathf.Abs(local.x) < 3.7f) continue;
                bool collision = extras.Any(b =>
                {
                    Vector3 e = anchor.InverseTransformPoint(b.center);
                    float halfWidth = (Mathf.Abs(anchor.right.x) * b.extents.x + Mathf.Abs(anchor.right.z) * b.extents.z) / unit;
                    return Mathf.Abs(p.x - e.x) < halfWidth + .6f && Mathf.Abs(p.z - e.z) < 2.2f;
                });
                if (!collision) return p;
            }
            throw new InvalidOperationException("작품 옆에 소품을 안전하게 둘 자리가 없습니다: " + anchor.name + ". 액자 위치를 확인해 주세요.");
        }
        private static void Lighting(Scene scene, Transform root, DarkArt a, Camera camera, float unit)
        {
            foreach (var volume in DarkGalleryInstaller.All<Volume>(scene).Where(v => v.isGlobal && !v.transform.IsChildOf(root))) volume.enabled = false;
            foreach (var light in DarkGalleryInstaller.All<Light>(scene).Where(l => !l.transform.IsChildOf(root))) light.enabled = false;
            RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DarkArt.Hex("#9CA6B2");
            RenderSettings.ambientEquatorColor = DarkArt.Hex("#85827B");
            RenderSettings.ambientGroundColor = DarkArt.Hex("#68605A"); RenderSettings.ambientIntensity = 1;
            var main = a.Group("Neutral interior visibility", root).AddComponent<Light>();
            main.type = LightType.Directional; main.color = DarkArt.Hex("#FFF4E5"); main.intensity = .85f;
            main.transform.rotation = Quaternion.Euler(48, -32, 0); main.shadows = LightShadows.None; RenderSettings.sun = main;
            // Wide, scaled practical lights illuminate details; ambient and directional light keep corners visible.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, a.folder + "/InteriorReadableGrade.asset");
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var color = profile.Add<ColorAdjustments>(true); color.postExposure.value = .2f; color.contrast.value = 0; color.saturation.value = 0;
            var bloom = profile.Add<Bloom>(true); bloom.threshold.value = 1.5f; bloom.intensity.value = .06f; bloom.scatter.value = .35f;
            profile.Add<Vignette>(true).intensity.value = 0;
            foreach (var effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
            var volumeNew = a.Group("Readable interior grading", root).AddComponent<Volume>(); volumeNew.isGlobal = true; volumeNew.priority = 40; volumeNew.sharedProfile = profile;
            if (camera != null)
            {
                var data = camera.GetComponent<UniversalAdditionalCameraData>() ?? camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.volumeLayerMask |= 1; camera.allowHDR = true;
            }
            EditorUtility.SetDirty(profile);
        }
    }
}
