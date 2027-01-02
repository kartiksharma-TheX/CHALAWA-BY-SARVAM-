using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Racing;
using Apex.Vehicles;
using Apex.Garage;
using Apex.Progression;

namespace Apex.UI
{
    /// <summary>
    /// Main menu, world map, event select, collection, profile, credits and settings.
    /// Every button is wired; locked content explains why.
    /// </summary>
    public static class MenuScreens
    {
        private const int PanelColor = 0x0C0C12CC;

        private static Panel ApexPanel(UIManager ui, string name) =>
            ui.MakePanel(name, new Color(0.035f, 0.035f, 0.055f, 0.97f));

        private static RectTransform RT(Panel p) => (RectTransform)p.GameObject.transform;

        public static GameObject BuildMainMenu(UIManager ui)
        {
            var panel = ApexPanel(ui, "MainMenu");
            // Asphalt-style split layout: left UI column, right side shows the live 3D showcase car.
            var panelRt = RT(panel);
            panelRt.anchorMin = new Vector2(0f, 0f);
            panelRt.anchorMax = new Vector2(0.46f, 1f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            panel.GameObject.GetComponent<Image>().color = new Color(0.030f, 0.030f, 0.048f, 0.88f);
            var keyArt = Resources.Load<Texture2D>("Art/menu_keyart");
            if (keyArt != null)
            {
                var art = new GameObject("KeyArt", typeof(RectTransform));
                art.transform.SetParent(panel.GameObject.transform, false);
                var artRt = (RectTransform)art.transform;
                artRt.anchorMin = Vector2.zero; artRt.anchorMax = Vector2.one;
                artRt.offsetMin = Vector2.zero; artRt.offsetMax = Vector2.zero;
                artRt.SetSiblingIndex(0); // behind all menu widgets
                var raw = art.AddComponent<RawImage>();
                raw.texture = keyArt;
                raw.color = new Color(0.42f, 0.42f, 0.48f, 1f); // darken so buttons stay readable
                raw.raycastTarget = false;
            }
            var progression = SafeProgression();

            var title = panel.AddText("Title", "APEX", 118, TextAnchor.MiddleCenter, new Color(0.96f, 0.96f, 1f), FontStyle.Bold);
            Anchor(RT(panel), (RectTransform)title.transform, new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(700f, 170f));
            var sub = panel.AddText("Subtitle", "W O R L D   T O U R", 30, TextAnchor.MiddleCenter, new Color(0.85f, 0.15f, 0.13f), FontStyle.Bold);
            Anchor(RT(panel), (RectTransform)sub.transform, new Vector2(0.5f, 0.775f), Vector2.zero, new Vector2(700f, 60f));

            string statsLine = progression != null
                ? $"LV {progression.Profile.level}  ·  {progression.Profile.credits:N0} CR  ·  {progression.Profile.racesWon} WINS"
                : "OFFLINE MODE";
            var stats = panel.AddText("Stats", statsLine, 22, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.8f));
            Anchor(RT(panel), (RectTransform)stats.transform, new Vector2(0.5f, 0.715f), Vector2.zero, new Vector2(700f, 44f));

            float y = 0.60f, step = 0.086f;
            void MenuButton(string label, Action onClick, Color? bg = null)
            {
                var b = panel.AddButton(label.Replace(" ", ""), label, new Vector2(0f, (y - 0.5f) * 1080f), new Vector2(500f, 78f), onClick, bg, 33);
                SetAnchor((RectTransform)b.transform, new Vector2(0.5f, y), true);
                y -= step;
            }

            MenuButton("RACE", () => ui.ShowScreen(BuildMapSelect(ui), pushBack: true), new Color(0.72f, 0.08f, 0.08f));
            MenuButton("GARAGE", () => GarageNavigator.Open(ui, pushBack: true));
            MenuButton("COLLECTION", () => ui.ShowScreen(BuildCollection(ui), pushBack: true));
            MenuButton("PROFILE", () => ui.ShowScreen(BuildProfile(ui), pushBack: true));
            MenuButton("SETTINGS", () => ui.ShowScreen(BuildSettings(ui), pushBack: true));
            MenuButton("CREDITS", () => ui.ShowScreen(BuildCredits(ui), pushBack: true));
            return panel.GameObject;
        }

        public static GameObject BuildMapSelect(UIManager ui)
        {
            var panel = ApexPanel(ui, "MapSelect");
            Header(panel, "WORLD TOUR — SELECT DESTINATION", ui);

            var progression = SafeProgression();
            var defs = TrackCatalog.All;
            int cols = 4;
            const float cardW = 420f, cardH = 360f, gapX = 40f, gapY = 46f;
            float startX = -1.5f * (cardW + gapX);
            for (int idx = 0; idx < defs.Count; idx++)
            {
                var def = defs[idx];
                int row = idx / cols, col = idx % cols;
                float x = startX + col * (cardW + gapX);
                float yPos = 132f - row * (cardH + gapY);
                BuildMapCard(panel, ui, def, progression, row, col, x, yPos, cardW, cardH);
            }
            BackButton(panel, ui, new Vector2(0.5f, 0.055f));
            return panel.GameObject;
        }

        private static void BuildMapCard(Panel panel, UIManager ui, TrackDefinition def,
            ProgressionService progression, int row, int col, float x, float yPos, float cardW, float cardH)
        {
            bool unlocked = progression == null || progression.Profile.level >= 1; // maps open from the start; cars gate by level

            var artTex = Resources.Load<Texture2D>("Art/maps/" + def.id);
            var cardGo = new GameObject("MapCard_" + def.id, typeof(RectTransform), typeof(RawImage), typeof(Button));
            cardGo.transform.SetParent(panel.GameObject.transform, false);
            var crt = (RectTransform)cardGo.transform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(cardW, cardH);
            crt.anchoredPosition = new Vector2(x, yPos);
            var raw = cardGo.GetComponent<RawImage>();
            raw.texture = artTex;
            raw.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f, 1f);
            raw.raycastTarget = true;
            var btn = cardGo.GetComponent<Button>();
            btn.targetGraphic = raw;
            if (unlocked) btn.onClick.AddListener(() => ui.ShowScreen(BuildEventSelect(ui, def), pushBack: true));
            else btn.interactable = false;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            btn.colors = colors;

            // Bottom scrim for text legibility.
            var scrimGo = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
            scrimGo.transform.SetParent(cardGo.transform, false);
            var srt = (RectTransform)scrimGo.transform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0.34f);
            srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            scrimGo.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.72f);
            scrimGo.GetComponent<Image>().raycastTarget = false;

            var name = panel.AddText(def.id + "Name", def.displayName.ToUpper(), 26, TextAnchor.MiddleCenter,
                Color.white, FontStyle.Bold);
            name.transform.SetParent(cardGo.transform, false);
            var nrt = (RectTransform)name.transform;
            nrt.anchorMin = new Vector2(0.06f, 0.14f); nrt.anchorMax = new Vector2(0.94f, 0.30f);
            nrt.offsetMin = Vector2.zero; nrt.offsetMax = Vector2.zero;
            name.raycastTarget = false;
            name.horizontalOverflow = HorizontalWrapMode.Wrap;

            var meta = panel.AddText(def.id + "Meta", $"REC {def.recommendedRating}  ·  {def.weather}", 17,
                TextAnchor.MiddleCenter, new Color(0.78f, 0.78f, 0.85f));
            meta.transform.SetParent(cardGo.transform, false);
            var mrt = (RectTransform)meta.transform;
            mrt.anchorMin = new Vector2(0.06f, 0.035f); mrt.anchorMax = new Vector2(0.94f, 0.135f);
            mrt.offsetMin = Vector2.zero; mrt.offsetMax = Vector2.zero;
            meta.raycastTarget = false;
        }

        public static GameObject BuildEventSelect(UIManager ui, TrackDefinition track)
        {
            var panel = ApexPanel(ui, "EventSelect");
            var progression = SafeProgression();
            Header(panel, track.displayName.ToUpper(), ui);

            var desc = panel.AddText("Desc", track.description, 20, TextAnchor.MiddleCenter, new Color(0.7f, 0.7f, 0.75f));
            Anchor(RT(panel), (RectTransform)desc.transform, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1500f, 60f));

            int y = 0;
            foreach (var ev in EventCatalog.ForMap(track.id))
            {
                bool unlocked = progression == null || progression.Profile.level >= ev.UnlockLevel;
                float yPos = 350f - y * 64f;
                string label = unlocked ? ev.Name.ToUpper() : $"LV {ev.UnlockLevel} — {ev.Name.ToUpper()}";
                var btn = panel.AddButton("ev_" + ev.Mode, label, new Vector2(-240f, yPos), new Vector2(900f, 56f),
                    unlocked ? () =>
                    {
                        ui.ClearBackStack();
                        bool started = ui.OnEventSelected != null && ui.OnEventSelected(track.id, ev.Mode, ev.Laps);
                        if (!started) ui.ShowMainMenu();
                    } : (Action)null,
                    unlocked ? new Color(0.10f, 0.10f, 0.15f) : new Color(0.06f, 0.06f, 0.08f), 17);
                var txt = btn.GetComponentInChildren<Text>();
                if (!unlocked) txt.color = new Color(0.45f, 0.45f, 0.5f);
                var detail = panel.AddText("ev_d_" + ev.Mode, ev.Description, 14, TextAnchor.MiddleLeft, new Color(0.6f, 0.6f, 0.68f));
                Anchor(RT(panel), (RectTransform)detail.transform, new Vector2(0.5f, 0.5f), new Vector2(430f, yPos), new Vector2(560f, 52f));
                y++;
            }
            BackButton(panel, ui, new Vector2(0.5f, 0.05f));
            return panel.GameObject;
        }

        public static GameObject BuildCollection(UIManager ui)
        {
            var panel = ApexPanel(ui, "Collection");
            Header(panel, "VEHICLE COLLECTION", ui);
            var progression = SafeProgression();
            var garage = SafeGarage();

            int col = 0, row = 0;
            foreach (var def in VehicleCatalog.All)
            {
                bool owned = progression == null || progression.IsOwned(def.id);
                bool meetsLevel = progression == null || progression.MeetsUnlockRequirement(def);
                float x = -640f + col * 425f;
                float yPos = 260f - row * 175f;
                string tag = owned ? "OWNED" : (meetsLevel ? $"{def.purchaseCredits:N0} CR" : $"LV {def.unlockLevel} REQ");
                var btn = panel.AddButton("car_" + def.id, def.displayName,
                    new Vector2(x, yPos), new Vector2(385f, 135f),
                    () =>
                    {
                        if (owned || garage == null || progression == null) return;
                        if (progression.TryPurchase(def)) ui.ShowScreen(BuildCollection(ui)); // rebuild to reflect purchase
                    },
                    owned ? new Color(0.08f, 0.12f, 0.08f) : new Color(0.10f, 0.10f, 0.14f), 20);
                var txt = btn.GetComponentInChildren<Text>();
                var label = new StringBuilder();
                label.AppendLine(def.displayName);
                label.AppendLine($"{def.vehicleClass} · {def.originCountry}");
                label.Append(tag);
                txt.text = label.ToString();
                col++;
                if (col >= 4) { col = 0; row++; }
            }
            BackButton(panel, ui, new Vector2(0.5f, 0.05f));
            return panel.GameObject;
        }

        public static GameObject BuildProfile(UIManager ui)
        {
            var panel = ApexPanel(ui, "Profile");
            Header(panel, "DRIVER PROFILE", ui);
            var progression = SafeProgression();
            if (progression == null)
            {
                panel.AddText("Offline", "Profile unavailable in offline mode.", 28);
                BackButton(panel, ui, new Vector2(0.5f, 0.06f));
                return panel.GameObject;
            }
            var p = progression.Profile;
            long baseXp = 0;
            for (int i = 1; i < p.level; i++) baseXp += ApexMath.XpForLevel(i);
            long need = Math.Max(1, ApexMath.XpForLevel(p.level));
            float xpFrac = Mathf.Clamp01((p.xp - baseXp) / (float)need);

            var name = panel.AddText("Name", p.playerName.ToUpper(), 64, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor(RT(panel), (RectTransform)name.transform, new Vector2(0.5f, 0.70f), Vector2.zero, new Vector2(900f, 90f));
            var level = panel.AddText("Level", $"LEVEL {p.level}", 40, TextAnchor.MiddleCenter, new Color(0.9f, 0.2f, 0.16f), FontStyle.Bold);
            Anchor(RT(panel), (RectTransform)level.transform, new Vector2(0.5f, 0.63f), Vector2.zero, new Vector2(600f, 60f));
            panel.AddSlider("XpBar", new Vector2(0f, 130f), new Vector2(720f, 36f), xpFrac, null);

            var stats = panel.AddText("Stats",
                $"RACES   {p.racesCompleted}\nWINS    {p.racesWon}\nGARAGE  {p.ownedVehicleIds.Count}/{VehicleCatalog.All.Count}\nACHIEVEMENTS   {p.achievements.Count}\nCAREER CHAPTER   {p.careerChapter}",
                30, TextAnchor.UpperLeft, new Color(0.85f, 0.85f, 0.9f));
            Anchor(RT(panel), (RectTransform)stats.transform, new Vector2(0.5f, 0.40f), Vector2.zero, new Vector2(760f, 320f));

            var ach = string.Join("\n", p.achievements.Select(a => "◆ " + a));
            if (string.IsNullOrEmpty(ach)) ach = "Complete races to unlock achievements.";
            var achText = panel.AddText("Achievements", ach, 22, TextAnchor.UpperLeft, new Color(0.7f, 0.7f, 0.76f));
            Anchor(RT(panel), (RectTransform)achText.transform, new Vector2(0.5f, 0.20f), Vector2.zero, new Vector2(900f, 220f));
            BackButton(panel, ui, new Vector2(0.5f, 0.055f));
            return panel.GameObject;
        }

        public static GameObject BuildCredits(UIManager ui)
        {
            var panel = ApexPanel(ui, "Credits");
            Header(panel, "CREDITS", ui);
            var body = panel.AddText("Body",
                "APEX: WORLD TOUR\n\n" +
                "Creative Direction & Engineering\nApex Interactive\n\n" +
                "Engine\nUnity 6000.3.30f1 · Universal Render Pipeline\n\n" +
                "Vehicle models are original works generated for this project, with one exception:\n" +
                "APEX CONCEPT ONE — \"Car Concept\" by Eric Chadwick / Darmstadt Graphics Group GmbH,\n" +
                "CC BY 4.0 · Khronos glTF Sample Assets · based on a public-domain model by Unity Fan.\n" +
                "Modifications: converted GLB→OBJ, plate badge texture replaced with original APEX branding.\n" +
                "Carbon fibre weave maps — BabylonJS Assets (ClearCoatShaderBall), CC BY 4.0.\n" +
                "Road surface — ambientCG Asphalt033 scans (CC0), composite lane markings by Apex Interactive.\n\n" +
                "Six original CC0 racing cars — Bluehour, Longnote, Broadside, Windshift, Quickstep, Skipjack\n" +
                "by Zuujis, CC0 1.0 · github.com/zuujis-cc0/free-game-assets-cars · no attribution required.\n" +
                "HDRI skyboxes — ambientCG DaySkyHDRI026A & EveningSkyHDRI017A (2K), CC0 1.0.\n" +
                "Road decals — ambientCG AsphaltDamage001 & RoadLines019A, CC0 1.0.\n" +
                "Terrain PBR — Poly Haven ground materials (sand, snow, grass, gravel), CC0 1.0.\n" +
                "Modifications: GLB→OBJ conversion, URP/Lit remaps, runtime paint tinting.\n\n" +
                "Fonts & UI\nSystem fonts · original interface\n\n" +
                "Special Thanks\nThe racing community\n\n" +
                "© 2027 Apex Interactive. All rights reserved.",
                24, TextAnchor.MiddleCenter, new Color(0.82f, 0.82f, 0.88f));
            Anchor(RT(panel), (RectTransform)body.transform, new Vector2(0.5f, 0.47f), Vector2.zero, new Vector2(1100f, 620f));
            BackButton(panel, ui, new Vector2(0.5f, 0.06f));
            return panel.GameObject;
        }

        public static GameObject BuildSettings(UIManager ui)
        {
            var panel = ApexPanel(ui, "Settings");
            Header(panel, "SETTINGS", ui);
            var progression = SafeProgression();
            var settings = progression?.Profile.settings;
            float y = 300f, step = 96f;
            Action<string, string, Action> Row = (label, value, onClick) =>
            {
                var b = panel.AddButton(label, label + "   —   " + value, new Vector2(-170f, y), new Vector2(760f, 78f), onClick, new Color(0.09f, 0.09f, 0.13f), 26);
                y -= step;
            };

            Row("GRAPHICS QUALITY", QualityName(settings == null ? -1 : settings.quality), () =>
            {
                if (settings == null) return;
                settings.quality = (settings.quality + 1) % 5; // -1 device, 0..3 explicit
                ApplyQuality(settings.quality);
            });
            Row("FPS LIMIT", FpsName(settings == null ? -1 : settings.fpsLimit), () =>
            {
                if (settings == null) return;
                int[] presets = { -1, 30, 60, 90, 120 };
                int next = Array.IndexOf(presets, settings.fpsLimit);
                settings.fpsLimit = presets[(next + 1) % presets.Length];
                if (settings.fpsLimit > 0) ApexQuality.FpsLimit = settings.fpsLimit;
            });
            Row("CAMERA", CameraName(settings == null ? 0 : settings.cameraMode), () =>
            {
                if (settings == null) return;
                settings.cameraMode = (settings.cameraMode + 1) % 4; // chase, close, hood, cockpit
            });
            Row("CONTROL LAYOUT", settings?.controlLayout ?? "default", () =>
            {
                if (settings == null) return;
                string[] layouts = { "default", "lefty", "compact", "minimal" };
                int next = Array.IndexOf(layouts, settings.controlLayout);
                settings.controlLayout = layouts[(next + 1) % layouts.Length];
            });

            var sensLabel = panel.AddText("SensLabel", $"STEERING SENSITIVITY   {(settings?.steeringSensitivity ?? 1f):0.0}x", 24,
                TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
            Anchor(RT(panel), (RectTransform)sensLabel.transform, new Vector2(0.5f, 0.5f), new Vector2(-170f, y), new Vector2(760f, 40f));
            y -= 54f;
            panel.AddSlider("SensSlider", new Vector2(-170f, y), new Vector2(600f, 34f),
                Mathf.InverseLerp(0.5f, 2f, settings?.steeringSensitivity ?? 1f),
                v => { if (settings != null) settings.steeringSensitivity = Mathf.Lerp(0.5f, 2f, v); });
            y -= step;

            if (settings != null)
            {
                panel.AddToggle("TiltToggle", "TILT STEERING", new Vector2(-170f, y), settings.tiltSteering,
                    v => settings.tiltSteering = v);
                y -= step;
                panel.AddToggle("VibrationToggle", "VIBRATION", new Vector2(-170f, y), settings.vibration,
                    v => settings.vibration = v);
                y -= step;
            }

            if (settings != null)
            {
                VolRow(panel, "MASTER VOLUME", settings.masterVolume, v => settings.masterVolume = v, ref y);
                VolRow(panel, "MUSIC VOLUME", settings.musicVolume, v => settings.musicVolume = v, ref y);
                VolRow(panel, "SFX VOLUME", settings.sfxVolume, v => settings.sfxVolume = v, ref y);
                Apex.Audio.ApexAudio.ApplyVolumes(settings);
            }

            BackButton(panel, ui, new Vector2(0.5f, 0.05f), "SAVE & BACK");
            return panel.GameObject;
        }

        // ---------- shared bits ----------

        private static void VolRow(Panel panel, string label, float value, Action<float> setter, ref float y)
        {
            var t = panel.AddText(label, label + $"   {value:0.00}", 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
            Anchor((RectTransform)panel.GameObject.transform, (RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(-170f, y), new Vector2(760f, 36f));
            y -= 50f;
            panel.AddSlider(label + "Slider", new Vector2(-170f, y), new Vector2(600f, 34f), value,
                v =>
                {
                    setter(v);
                    t.text = label + $"   {v:0.00}";
                    var progression = SafeProgression();
                    if (progression != null) Apex.Audio.ApexAudio.ApplyVolumes(progression.Profile.settings);
                });
            y -= 88f;
        }

        private static void Header(Panel panel, string title, UIManager ui)
        {
            var t = panel.AddText("Header", title, 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor((RectTransform)panel.GameObject.transform, (RectTransform)t.transform, new Vector2(0.5f, 0.92f), Vector2.zero, new Vector2(1700f, 70f));
            var line = panel.AddImage("HeaderLine", Vector2.zero, new Vector2(1500f, 4f), new Color(0.8f, 0.1f, 0.1f));
            Anchor((RectTransform)panel.GameObject.transform, (RectTransform)line.transform, new Vector2(0.5f, 0.875f), Vector2.zero, new Vector2(1500f, 4f));
        }

        private static void BackButton(Panel panel, UIManager ui, Vector2 anchor, string label = "BACK")
        {
            var b = panel.AddButton("Back", label, Vector2.zero, new Vector2(340f, 72f), () => ui.GoBack(), new Color(0.12f, 0.12f, 0.17f), 26);
            SetAnchor((RectTransform)b.transform, anchor, true);
        }

        private static void Anchor(RectTransform parent, RectTransform child, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            child.anchorMin = anchor; child.anchorMax = anchor;
            child.pivot = new Vector2(0.5f, 0.5f);
            child.anchoredPosition = offset;
            child.sizeDelta = size;
        }

        private static void SetAnchor(RectTransform rt, Vector2 anchor, bool keepOffset)
        {
            if (keepOffset)
            {
                rt.anchorMin = anchor; rt.anchorMax = anchor;
                rt.anchoredPosition = Vector2.zero;
            }
            else { rt.anchorMin = anchor; rt.anchorMax = anchor; }
        }

        private static string QualityName(int q) => q switch { -1 => "DEVICE DEFAULT", 0 => "LOW", 1 => "MEDIUM", 2 => "HIGH", 3 => "ULTRA", _ => "?" };
        private static string FpsName(int f) => f <= 0 ? "QUALITY PRESET" : f + " FPS";
        private static string CameraName(int c) => c switch { 0 => "CHASE", 1 => "CLOSE CHASE", 2 => "HOOD", 3 => "COCKPIT", _ => "CHASE" };

        private static void ApplyQuality(int q)
        {
            if (q < 0) ApexQuality.Current = ApexQuality.DefaultForDevice();
            else ApexQuality.Current = (ApexQualityLevel)Mathf.Clamp(q, 0, 3);
        }

        private static ProgressionService SafeProgression()
        {
            return ServiceLocator.TryResolve<ProgressionService>(out var p) ? p : null;
        }

        private static GarageService SafeGarage()
        {
            return ServiceLocator.TryResolve<GarageService>(out var g) ? g : null;
        }
    }

    /// <summary>Entry points for UI assemblies to reach the garage screen without circular refs.</summary>
    public static class GarageNavigator
    {
        public static Func<UIManager, bool, GameObject> Factory;
        public static void Open(UIManager ui, bool pushBack)
        {
            if (Factory != null) ui.ShowScreen(Factory(ui, pushBack), pushBack: pushBack);
        }
    }
}
