using System;
using System.Text;
using UnityEngine;
namespace COW.GamePlay
{
    // ── ZENTRAX UI system (scratch rebuild) ────────────────────────────────
    // One generic renderer drives every tab from a control registry with
    // stable internal IDs. Display labels, order, tab assignment and
    // visibility can be overridden by the signed server layout (protocol 3);
    // unknown IDs are always ignored and the built-in default layout (the
    // approved placement) is the fallback for every failure mode.
    public partial class SceneEditBoxSelectTool
    {
        // Control types
        public const int UI_TOGGLE = 0, UI_SLIDER = 1, UI_SEGMENT = 2, UI_DROPDOWN = 3, UI_COLOR = 4, UI_BUTTON = 5, UI_LABEL = 6;

        // Registry (parallel arrays, built once in MzUiRegistryInit)
        public static int MzCtrlCount;
        public static string[] MzCtrlIds, MzCtrlTabs, MzCtrlLabels, MzCtrlUnits, MzCtrlOptions, MzCtrlSections;
        public static int[] MzCtrlTypes, MzCtrlOrder, MzCtrlVisible;
        public static float[] MzCtrlMinF, MzCtrlMaxF;
        public static string[] MzTabIds, MzTabLabels, MzTabIcons;

        // Runtime layout (defaults, optionally overridden by server config)
        public static int MzRtTabCount;
        public static string[] MzRtTabIds, MzRtTabLabels, MzRtTabIcons;
        public static int[] MzRtOrder;
        public static bool MzRtLayoutFromServer;

        // Interaction state
        public static string MzSliderActiveId;
        public static string MzPopupCtrlId;
        public static int MzPopupScroll;
        public static float MzPopupAnim;
        public static bool MzDialogOpen;
        public static string MzDialogTitle, MzDialogBody, MzDialogConfirm, MzDialogAction;
        public static float MzDialogAnim;
        public static float MzTabFade = 1f;
        public static int MzLastTabDrawn = -1;
        public static float MzThemeFade = 1f;
        public static bool MzReduceMotion;
        public static string MzToastMsg;
        public static float MzToastUntil;
        public static int MzUiCaughtErrors;
        public static bool MzColorEditorOpen;
        public static int MzColorTargetUi; // 0 menu accent, 1 fov color

        // Scroll state per tab slot (max 8 tabs)
        public static float[] MzScrollOff, MzScrollTgt;
        public static float MzScrollDownY, MzScrollStartY;
        public static bool MzScrollInitDone;

        public static int MzCtrlIndex(string id)
        {
            if (MzCtrlIds == null) MzUiRegistryInit();
            for (int i = 0; i < MzCtrlCount; i++) if (MzCtrlIds[i] == id) return i;
            return -1;
        }
        public static void MzCtrlAdd(string id, string tab, int type, string label, string section, string options, float minV, float maxV, string unit)
        {
            int i = MzCtrlCount++;
            MzCtrlIds[i] = id; MzCtrlTabs[i] = tab; MzCtrlTypes[i] = type; MzCtrlLabels[i] = label;
            MzCtrlSections[i] = section; MzCtrlOptions[i] = options; MzCtrlMinF[i] = minV; MzCtrlMaxF[i] = maxV; MzCtrlUnits[i] = unit;
            MzCtrlOrder[i] = i; MzCtrlVisible[i] = 1;
        }
        public static void MzUiRegistryInit()
        {
            if (MzCtrlIds != null) return;
            int cap = 64;
            MzCtrlIds = new string[cap]; MzCtrlTabs = new string[cap]; MzCtrlLabels = new string[cap];
            MzCtrlUnits = new string[cap]; MzCtrlOptions = new string[cap]; MzCtrlSections = new string[cap];
            MzCtrlTypes = new int[cap]; MzCtrlOrder = new int[cap]; MzCtrlVisible = new int[cap];
            MzCtrlMinF = new float[cap]; MzCtrlMaxF = new float[cap];
            MzTabIds = new string[4]; MzTabLabels = new string[4]; MzTabIcons = new string[4];
            MzTabIds[0] = "visuals"; MzTabLabels[0] = "Visuals"; MzTabIcons[0] = "eye";
            MzTabIds[1] = "aimbot"; MzTabLabels[1] = "Aimbot"; MzTabIcons[1] = "crosshair";
            MzTabIds[2] = "misc"; MzTabLabels[2] = "Misc"; MzTabIcons[2] = "box";
            MzTabIds[3] = "settings"; MzTabLabels[3] = "Settings"; MzTabIcons[3] = "gear";
            // AIMBOT (approved placement order)
            MzCtrlAdd("aim.aimbot", "aimbot", UI_TOGGLE, "Aimbot", "", "", 0, 1, "");
            MzCtrlAdd("aim.silent", "aimbot", UI_TOGGLE, "Silent Aim", "", "", 0, 1, "");
            MzCtrlAdd("aim.visibility", "aimbot", UI_TOGGLE, "Visibility Check", "", "", 0, 1, "");
            MzCtrlAdd("aim.target_part", "aimbot", UI_SEGMENT, "Target Part", "", "Head|Neck|Body", 0, 2, "");
            MzCtrlAdd("aim.fov_size", "aimbot", UI_SLIDER, "FOV Size", "", "", 20, 480, "px");
            MzCtrlAdd("aim.range", "aimbot", UI_SLIDER, "Aim Range", "", "", 50, 300, "m");
            MzCtrlAdd("aim.headshot_rate", "aimbot", UI_SLIDER, "Headshot %", "", "", 0, 100, "%");
            MzCtrlAdd("aim.priority", "aimbot", UI_SEGMENT, "Priority", "", "Near Crosshair|By Health", 0, 1, "");
            MzCtrlAdd("aim.smooth", "aimbot", UI_SLIDER, "Smooth", "", "", 0, 100, "");
            // VISUALS (approved placement order)
            MzCtrlAdd("vis.fov_circle", "visuals", UI_TOGGLE, "Show FOV Circle", "", "", 0, 1, "");
            MzCtrlAdd("vis.target_line", "visuals", UI_TOGGLE, "Aim Target Line", "", "", 0, 1, "");
            MzCtrlAdd("vis.esp_master", "visuals", UI_TOGGLE, "ESP Master", "", "", 0, 1, "");
            MzCtrlAdd("vis.box", "visuals", UI_TOGGLE, "Box ESP", "", "", 0, 1, "");
            MzCtrlAdd("vis.line", "visuals", UI_TOGGLE, "Line ESP", "", "", 0, 1, "");
            MzCtrlAdd("vis.skeleton", "visuals", UI_TOGGLE, "Skeleton ESP", "", "", 0, 1, "");
            MzCtrlAdd("vis.name", "visuals", UI_TOGGLE, "Name ESP", "", "", 0, 1, "");
            MzCtrlAdd("vis.health", "visuals", UI_TOGGLE, "Health Bar", "", "", 0, 1, "");
            MzCtrlAdd("vis.distance", "visuals", UI_TOGGLE, "Distance ESP", "", "", 0, 1, "");
            MzCtrlAdd("vis.enemy_count", "visuals", UI_TOGGLE, "Enemy Count", "", "", 0, 1, "");
            MzCtrlAdd("vis.indicators", "visuals", UI_TOGGLE, "360 Indicators", "", "", 0, 1, "");
            MzCtrlAdd("vis.line_origin", "visuals", UI_SEGMENT, "Line Origin", "", "Bottom|Center|Top", 0, 2, "");
            MzCtrlAdd("vis.esp_range", "visuals", UI_SLIDER, "ESP Range", "", "", 30, 300, "m");
            // MISC (approved placement order)
            MzCtrlAdd("misc.auto_fire", "misc", UI_TOGGLE, "Auto Fire", "", "", 0, 1, "");
            MzCtrlAdd("misc.auto_delay", "misc", UI_SLIDER, "AutoFire Delay", "", "", 0, 500, "ms");
            MzCtrlAdd("misc.hide_anim", "misc", UI_TOGGLE, "Hide Autofire Anim", "", "", 0, 1, "");
            MzCtrlAdd("misc.unlimited_ammo", "misc", UI_TOGGLE, "Unlimited Ammo", "", "", 0, 1, "");
            MzCtrlAdd("misc.rapid_fire", "misc", UI_TOGGLE, "Rapid Fire", "", "", 0, 1, "");
            // SETTINGS (grouped by section at draw time)
            MzCtrlAdd("set.save_config", "settings", UI_BUTTON, "Save Current Configuration", "Configuration Management", "", 0, 0, "");
            MzCtrlAdd("set.config_export", "settings", UI_BUTTON, "Export Config", "Configuration Management", "", 0, 0, "");
            MzCtrlAdd("set.config_import", "settings", UI_BUTTON, "Import Config", "Configuration Management", "", 0, 0, "");
            MzCtrlAdd("set.theme", "settings", UI_DROPDOWN, "Theme", "Appearance", "Obsidian Dark|AMOLED Black|Pearl Light", 0, 2, "");
            MzCtrlAdd("set.accent", "settings", UI_COLOR, "Accent Color", "Appearance", "", 0, 0, "");
            MzCtrlAdd("set.opacity", "settings", UI_SLIDER, "Menu Opacity", "Appearance", "", 60, 100, "%");
            MzCtrlAdd("set.menu_size", "settings", UI_SEGMENT, "Menu Size", "Appearance", "Compact|Standard|Large", 0, 2, "");
            MzCtrlAdd("set.trigger_info", "settings", UI_LABEL, "Menu Trigger", "Interface Preferences", "", 0, 0, "");
            MzCtrlAdd("set.reduce_motion", "settings", UI_TOGGLE, "Reduce Animations", "Interface Preferences", "", 0, 1, "");
            MzCtrlAdd("set.language", "settings", UI_DROPDOWN, "Language", "Interface Preferences", "", 0, 7, "");
            MzCtrlAdd("set.license_info", "settings", UI_LABEL, "License / Account", "Account and License", "", 0, 0, "");
            MzCtrlAdd("set.change_key", "settings", UI_BUTTON, "Change Key", "Account and License", "", 0, 0, "");
            MzCtrlAdd("set.support", "settings", UI_BUTTON, "Support / Telegram", "Account and License", "", 0, 0, "");
            MzCtrlAdd("set.sign_out", "settings", UI_BUTTON, "Sign Out", "Account and License", "", 0, 0, "");
            MzCtrlAdd("set.reset", "settings", UI_BUTTON, "Reset All Menu Settings", "Reset and Recovery", "", 0, 0, "");
            MzCtrlAdd("set.diagnostics", "settings", UI_LABEL, "Diagnostics", "Reset and Recovery", "", 0, 0, "");
            // Hidden-live controls (review pending): registered for state
            // persistence and future re-enable, never drawn by default.
            MzCtrlAdd("aim.head_offset", "aimbot", UI_SLIDER, "Head Offset", "", "", 0, 15, "cm");
            MzCtrlAdd("aim.aimlag", "aimbot", UI_TOGGLE, "Aimlag", "", "", 0, 1, "");
            MzUIResetRuntimeLayout();
        }
        public static bool MzCtrlHiddenLive(string id)
        {
            // Smooth and Aimlag stay hidden until their review completes.
            return id == "aim.smooth" || id == "aim.aimlag" || id == "aim.head_offset";
        }
        public static void MzUIResetRuntimeLayout()
        {
            if (MzCtrlIds == null) return;
            MzRtTabCount = 4;
            MzRtTabIds = new string[8]; MzRtTabLabels = new string[8]; MzRtTabIcons = new string[8];
            for (int i = 0; i < 4; i++) { MzRtTabIds[i] = MzTabIds[i]; MzRtTabLabels[i] = MzTabLabels[i]; MzRtTabIcons[i] = MzTabIcons[i]; }
            MzRtOrder = new int[MzCtrlCount];
            for (int i = 0; i < MzCtrlCount; i++) { MzRtOrder[i] = i; MzCtrlVisible[i] = MzCtrlHiddenLive(MzCtrlIds[i]) ? 0 : 1; }
            MzRtLayoutFromServer = false;
        }
        public static int MzTabIconIndex(string icon)
        {
            if (icon == "eye") return 0;
            if (icon == "crosshair") return 1;
            if (icon == "box") return 2;
            if (icon == "gear") return 3;
            if (icon == "user") return 5;
            if (icon == "flame") return 6;
            if (icon == "wrench") return 8;
            if (icon == "tag") return 4;
            return 1;
        }
        // ── Value access by stable ID ──────────────────────────────────────
        public static float MzCtrlGetFloat(string id)
        {
            if (id == "aim.fov_size") return MzFov;
            if (id == "aim.range") return MzRange;
            if (id == "aim.headshot_rate") return MzHeadChance;
            if (id == "aim.smooth") return MzSmoothVal;
            if (id == "aim.head_offset") return MzHeadOffsetVal * 100f;
            if (id == "misc.auto_delay") return MzAutoDelayMs;
            if (id == "vis.esp_range") return MzEspRange;
            if (id == "set.opacity") return MzGlassOpacity * 100f;
            return 0f;
        }
        public static void MzCtrlSetFloat(string id, float v)
        {
            if (id == "aim.fov_size") { MzFov = Mathf.Clamp(v, 20f, MzFovMaximum()); MzSaveCoreSettings(); }
            else if (id == "aim.range") { MzRange = Mathf.Clamp(v, 50f, 300f); MzNextEsp = 0; MzSaveCoreSettings(); }
            else if (id == "aim.headshot_rate") { MzHeadChance = Mathf.Clamp((float)Math.Round((double)v), 0f, 100f); try { PlayerPrefs.SetString("gs.HeadChance.V1", ((int)MzHeadChance).ToString()); } catch (Exception) {} }
            else if (id == "aim.smooth") MzSmoothVal = (int)Mathf.Clamp(v, 0f, 100f);
            else if (id == "aim.head_offset") MzHeadOffsetVal = Mathf.Clamp(v, 0f, 15f) / 100f;
            else if (id == "misc.auto_delay") { MzAutoDelayMs = (int)Mathf.Clamp(v, 0f, 500f); try { PlayerPrefs.SetString("gs.AutoDelay", MzAutoDelayMs.ToString()); } catch (Exception) {} }
            else if (id == "vis.esp_range") { MzEspRange = Mathf.Clamp(v, 30f, 300f); MzNextEsp = 0; try { PlayerPrefs.SetString("gs.ESP.Range.V1", ((int)MzEspRange).ToString()); } catch (Exception) {} }
            else if (id == "set.opacity") { MzGlassDensitySet(v); }
            MzMarkDirty();
        }
        public static void MzGlassDensitySet(float pct)
        {
            float v = Mathf.Clamp(pct, 60f, 100f) / 100f;
            MzGlassOpacity = v;
            try { PlayerPrefs.SetString("gs.Glass.Density.V1", ((int)(v * 100f + .5f)).ToString()); } catch (Exception) {}
        }
        public static bool MzCtrlGetBool(string id)
        {
            if (id == "aim.aimbot") return MzSwitch[11];
            if (id == "aim.silent") return MzSwitch[12];
            if (id == "aim.visibility") return MzVisibilityOn();
            if (id == "vis.fov_circle") return MzSwitch[13];
            if (id == "vis.target_line") return MzSwitch[14];
            if (id == "vis.esp_master") return MzSwitch[0];
            if (id == "vis.box") return MzSwitch[1];
            if (id == "vis.line") return MzSwitch[10];
            if (id == "vis.skeleton") return MzSwitch[7];
            if (id == "vis.name") return MzSwitch[4];
            if (id == "vis.health") return MzSwitch[5];
            if (id == "vis.distance") return MzSwitch[6];
            if (id == "vis.enemy_count") return MzEnemyCounterEnabled;
            if (id == "vis.indicators") return MzSwitch[3];
            if (id == "misc.auto_fire") return MzSwitch[15];
            if (id == "misc.hide_anim") return MzHideAutoAnimation;
            if (id == "misc.unlimited_ammo") return MzNoReloadEnabled;
            if (id == "misc.rapid_fire") return MzRapidEnabled;
            if (id == "aim.aimlag") return MzAimlagEnabled;
            if (id == "set.reduce_motion") return MzReduceMotion;
            return false;
        }
        public static void MzCtrlSetBool(string id, bool on)
        {
            if (id == "aim.aimbot") MzSwitch[11] = on;
            else if (id == "aim.silent") MzSwitch[12] = on;
            else if (id == "aim.visibility") { MzSetVisibilityCheck(on); MzMarkDirty(); return; }
            else if (id == "vis.fov_circle") MzSwitch[13] = on;
            else if (id == "vis.target_line") MzSwitch[14] = on;
            else if (id == "vis.esp_master") MzSwitch[0] = on;
            else if (id == "vis.box") MzSwitch[1] = on;
            else if (id == "vis.line") MzSwitch[10] = on;
            else if (id == "vis.skeleton") MzSwitch[7] = on;
            else if (id == "vis.name") MzSwitch[4] = on;
            else if (id == "vis.health") MzSwitch[5] = on;
            else if (id == "vis.distance") MzSwitch[6] = on;
            else if (id == "vis.enemy_count") { MzEnemyCounterEnabled = on; try { PlayerPrefs.SetString("gs.EnemyCount.V1", on ? "1" : "0"); } catch (Exception) {} }
            else if (id == "vis.indicators") MzSwitch[3] = on;
            else if (id == "misc.auto_fire") MzSwitch[15] = on;
            else if (id == "misc.hide_anim") MzHideAutoAnimation = on;
            else if (id == "misc.unlimited_ammo") MzNoReloadEnabled = on;
            else if (id == "misc.rapid_fire") MzRapidEnabled = on;
            else if (id == "aim.aimlag") MzAimlagEnabled = on;
            else if (id == "set.reduce_motion") { MzReduceMotion = on; try { PlayerPrefs.SetString("gs.ReduceMotion", on ? "1" : "0"); } catch (Exception) {} MzMarkDirty(); return; }
            else return;
            if (id == "aim.aimbot" || id == "aim.silent" || id == "misc.auto_fire") MzResetAim();
            MzNextEsp = 0;
            MzSaveCoreSettings();
            MzMarkDirty();
        }
        public static int MzCtrlGetIndex(string id)
        {
            if (id == "aim.target_part") return MzTargetPart;
            if (id == "aim.priority") return MzGetTargetMode();
            if (id == "vis.line_origin") return MzLineOrigin == 2 ? 2 : (MzLineOrigin == 1 ? 1 : 0);
            if (id == "set.theme") return MzThemeMode;
            if (id == "set.menu_size") { string s = ""; try { s = PlayerPrefs.GetString("gs.MenuSize", ""); } catch (Exception) {} return s == "compact" ? 0 : (s == "large" ? 2 : 1); }
            if (id == "set.language") return MzLanguage;
            return 0;
        }
        public static void MzCtrlSetIndex(string id, int idx)
        {
            if (id == "aim.target_part") { MzTargetPart = idx < 0 ? 0 : (idx > 2 ? 2 : idx); MzAimNeck = MzTargetPart == 1; MzResetAim(); MzSaveCoreSettings(); }
            else if (id == "aim.priority") { MzSetTargetMode(idx == 1 ? 1 : 0); }
            else if (id == "vis.line_origin") { MzLineOrigin = idx == 0 ? 2 : (idx == 1 ? 1 : 0); MzNextEsp = 0; try { PlayerPrefs.SetString("gs.LineOrigin.V1", MzLineOrigin.ToString()); } catch (Exception) {} }
            else if (id == "set.theme") { MzSetThemeMode(idx); MzThemeFade = MzReduceMotion ? 1f : 0f; }
            else if (id == "set.menu_size") { string v = idx == 0 ? "compact" : (idx == 2 ? "large" : "standard"); try { PlayerPrefs.SetString("gs.MenuSize", v); } catch (Exception) {} MzServerMenuSizeSet = false; }
            else if (id == "set.language") { MzSetLanguage(idx < 0 ? 0 : (idx > 7 ? 7 : idx)); MzMarkDirty(); return; }
            else { MzMarkDirty(); return; }
            MzMarkDirty();
        }
        public static string MzCtrlIndexLabel(string id, int idx)
        {
            int i = MzCtrlIndex(id);
            if (i < 0) return "";
            return MzOptionAt(MzCtrlOptions[i], idx);
        }
        public static string MzOptionAt(string options, int idx)
        {
            if (String.IsNullOrEmpty(options)) return "";
            int want = idx, start = 0;
            for (int i = 0; i <= options.Length; i++)
            {
                if (i == options.Length || options[i] == '|')
                {
                    if (want == 0) return options.Substring(start, i - start);
                    want--; start = i + 1;
                }
            }
            return "";
        }
        public static int MzOptionCount(string options)
        {
            if (String.IsNullOrEmpty(options)) return 0;
            int n = 1;
            for (int i = 0; i < options.Length; i++) if (options[i] == '|') n++;
            return n;
        }
        // Animated value helpers (interruptible tweens, no layout changes)
        public static float MzAnim(float cur, float target, float dt)
        {
            if (MzReduceMotion) return target;
            float t = Mathf.Clamp(dt * 12f, 0f, 1f);
            float d = target - cur;
            if (d > -.001f && d < .001f) return target;
            return cur + d * t;
        }
        public static void MzToast(string msg, bool ok, float seconds)
        {
            MzToastMsg = (ok ? "" : "! ") + msg;
            MzToastUntil = Time.realtimeSinceStartup + (seconds > 0f ? seconds : 3.5f);
        }
        public static void MzOpenConfirm(string title, string body, string confirmLabel, string action)
        {
            MzDialogTitle = title; MzDialogBody = body; MzDialogConfirm = confirmLabel; MzDialogAction = action;
            MzDialogOpen = true; MzDialogAnim = MzReduceMotion ? 1f : 0f;
        }
        public static void MzDialogDispatch(string action)
        {
            if (action == "reset") MzUiResetAll();
            else if (action == "import") MzConfigImportApply();
            else if (action == "signout") MzLogout();
        }
        // ── Layout (server protocol 3) ───────────────────────────────────
        public static int MzTabIndexOfId(string id)
        {
            for (int i = 0; i < MzRtTabCount; i++) if (MzRtTabIds[i] == id) return i;
            return 0;
        }
        public static string MzUrlDecode(string s)
        {
            if (String.IsNullOrEmpty(s)) return "";
            byte[] buf = new byte[s.Length];
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '%' && i + 2 < s.Length)
                {
                    int hi = HexVal(s[i + 1]), lo = HexVal(s[i + 2]);
                    if (hi >= 0 && lo >= 0) { buf[n++] = (byte)(hi * 16 + lo); i += 2; continue; }
                }
                if (ch < 128) buf[n++] = (byte)ch;
                else { byte[] b = Encoding.UTF8.GetBytes(new string(ch, 1)); for (int j = 0; j < b.Length; j++) buf[n++] = b[j]; }
            }
            return Encoding.UTF8.GetString(buf, 0, n);
        }
        public static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }
        // Server layout wire format (protocol 3):
        //   ZLX1;T:<tabId>:<icon>:<titleUrlEnc>;C:<ctrlId>:<tabId>:<visible0/1>:<order>:<labelUrlEnc>
        // Tabs come first. Unknown tab/control IDs are ignored; labels are
        // percent-encoded by the server. Any malformed input falls back to
        // the built-in default layout.
        public static void MzApplyRemoteLayout(string layout)
        {
            try
            {
                if (String.IsNullOrEmpty(layout)) return;
                string[] parts = layout.Split(';');
                if (parts == null || parts.Length < 2 || parts[0] != "ZLX1") return;
                for (int i = 0; i < MzCtrlCount; i++) { MzCtrlVisible[i] = MzCtrlHiddenLive(MzCtrlIds[i]) ? 0 : 1; MzCtrlOrder[i] = i; MzCtrlTabs[i] = MzCtrlDefaultTab(MzCtrlIds[i]); }
                string[] ids = new string[8]; string[] labels = new string[8]; string[] icons = new string[8];
                int n = 0;
                for (int p = 0; p < parts.Length; p++)
                {
                    string[] f = parts[p].Split(':');
                    if (f == null || f.Length < 4 || f[0] != "T") continue;
                    string tid = f[1];
                    if (tid.Length == 0 || n >= 8) continue;
                    bool dup = false;
                    for (int j = 0; j < n; j++) if (ids[j] == tid) dup = true;
                    if (dup) continue;
                    ids[n] = tid; icons[n] = f[2]; labels[n] = MzUrlDecode(f[3]);
                    if (labels[n].Length == 0) labels[n] = tid;
                    n++;
                }
                if (n == 0) return;
                for (int p = 0; p < parts.Length; p++)
                {
                    string[] f = parts[p].Split(':');
                    if (f == null || f.Length < 6 || f[0] != "C") continue;
                    int ci = MzCtrlIndex(f[1]);
                    if (ci < 0) continue;
                    string ctab = f[2];
                    bool known = false;
                    for (int j = 0; j < n; j++) if (ids[j] == ctab) known = true;
                    if (known) MzCtrlTabs[ci] = ctab;
                    MzCtrlVisible[ci] = f[3] == "1" && !MzCtrlHiddenLive(f[1]) ? 1 : 0;
                    int ord;
                    if (Int32.TryParse(f[4], out ord)) MzCtrlOrder[ci] = 1000 + ord;
                    string lab = MzUrlDecode(f[5]);
                    if (lab.Length > 0 && lab.Length <= 40) MzCtrlLabels[ci] = lab;
                }
                MzRtTabCount = n;
                for (int i = 0; i < n; i++) { MzRtTabIds[i] = ids[i]; MzRtTabLabels[i] = labels[i]; MzRtTabIcons[i] = icons[i]; }
                MzRtLayoutFromServer = true;
                if (MzTab >= n) MzTab = 0;
            }
            catch (Exception) { MzUiCaughtErrors++; }
        }
        public static string MzCtrlDefaultTab(string id)
        {
            if (id.StartsWith("aim.")) return "aimbot";
            if (id.StartsWith("vis.")) return "visuals";
            if (id.StartsWith("misc.")) return "misc";
            return "settings";
        }
        // ── Scrolling tab content ────────────────────────────────────────
        public static void MzScrollInit()
        {
            if (MzScrollOff != null) return;
            MzScrollOff = new float[8]; MzScrollTgt = new float[8];
            MzScrollInitDone = true;
        }
        public static float MzControlHeight(int ci)
        {
            int t = MzCtrlTypes[ci];
            string id = MzCtrlIds[ci];
            if (t == UI_TOGGLE) return 46f;
            if (t == UI_SLIDER) return 60f;
            if (t == UI_SEGMENT) return 56f;
            if (t == UI_DROPDOWN) return 56f;
            if (t == UI_BUTTON) return 42f;
            if (t == UI_COLOR) return MzColorEditorOpen ? 196f : 46f;
            if (id == "set.license_info") return 66f;
            return 46f;
        }
        public static bool MzCtrlCondVisible(int ci)
        {
            if (MzCtrlVisible[ci] == 0) return false;
            // Headshot slider only makes sense while Silent is on.
            if (MzCtrlIds[ci] == "aim.headshot_rate" && !MzSwitch[12]) return false;
            return true;
        }
        // Collect visible registry indexes for a tab in display order.
        public static int MzCollectControls(string tabId, int[] scratch)
        {
            int n = 0;
            for (int i = 0; i < MzCtrlCount; i++)
            {
                if (MzCtrlTabs[i] != tabId) continue;
                if (!MzCtrlCondVisible(i)) continue;
                int pos = n++;
                while (pos > 0 && MzCtrlOrder[scratch[pos - 1]] > MzCtrlOrder[i]) { scratch[pos] = scratch[pos - 1]; pos--; }
                scratch[pos] = i;
            }
            return n;
        }
        public static int[] MzCtrlScratch;
        public static float MzDrawControls(string tabId, float x, float y, float w, float vpH)
        {
            MzScrollInit();
            if (MzCtrlScratch == null) MzCtrlScratch = new int[64];
            int slot = MzTab;
            if (slot < 0 || slot > 7) slot = 0;
            int n = MzCollectControls(tabId, MzCtrlScratch);
            float total = 12f;
            string lastSection = "";
            for (int k = 0; k < n; k++)
            {
                int ci = MzCtrlScratch[k];
                if (MzCtrlSections[ci].Length > 0 && MzCtrlSections[ci] != lastSection) { total += 34f; lastSection = MzCtrlSections[ci]; }
                total += MzControlHeight(ci) + 8f;
            }
            float maxOff = total - vpH;
            if (maxOff < 0f) maxOff = 0f;
            if (MzScrollTgt[slot] > maxOff) MzScrollTgt[slot] = maxOff;
            if (MzScrollTgt[slot] < 0f) MzScrollTgt[slot] = 0f;
            var e = Event.current;
            bool inert = MzDialogOpen || MzPopupCtrlId != null;
            if (MzDragMode == 8 && e != null && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                float delta = MzPointer.y - MzScrollDownY;
                if (Math.Abs(delta) > 6f) MzDragged = true;
                if (MzDragged) { MzScrollTgt[slot] = Mathf.Clamp(MzScrollStartY - delta, 0f, maxOff); if (MzPopupCtrlId != null) MzPopupCtrlId = null; }
                if (e.type == EventType.MouseUp) MzDragMode = 0;
            }
            float dt = MzReduceMotion ? 1f : Mathf.Clamp(Time.unscaledDeltaTime * 14f, 0f, 1f);
            MzScrollOff[slot] = MzTween(MzScrollOff[slot], MzScrollTgt[slot], dt);
            float cy = y - MzScrollOff[slot];
            float vpTop = y, vpBot = y + vpH;
            lastSection = "";
            for (int k = 0; k < n; k++)
            {
                int ci = MzCtrlScratch[k];
                if (MzCtrlSections[ci].Length > 0 && MzCtrlSections[ci] != lastSection)
                {
                    lastSection = MzCtrlSections[ci];
                    if (cy + 26f >= vpTop && cy <= vpBot) MzSectionKicker(x + 2f, cy + 6f, MzUiText(MzCtrlSections[ci].ToUpperInvariant()));
                    cy += 34f;
                }
                float h = MzControlHeight(ci);
                bool visible = cy >= vpTop - 2f && cy + h <= vpBot + 2f;
                if (visible) MzDrawControl(ci, x, cy, w, inert);
                cy += h + 8f;
            }
            // Scrollbar thumb
            if (maxOff > 0f)
            {
                float thumb = vpH * vpH / total;
                if (thumb < 24f) thumb = 24f;
                MzAccent(.15f * MzOpenAnim);
                MzFill(x + w + 4f, y, 3f, vpH, 1.5f);
                MzAccent(.88f * MzOpenAnim);
                MzFill(x + w + 4f, y + (vpH - thumb) * (maxOff > 0f ? MzScrollOff[slot] / maxOff : 0f), 3f, thumb, 1.5f);
            }
            // Begin scroll drag on empty content space (controls set their
            // own DragMode while drawing, which takes precedence).
            if (!inert && MzDragMode == 0 && e != null && e.type == EventType.MouseDown && new Rect(x, y, w, vpH).Contains(MzPointer))
            {
                MzDragMode = 8; MzScrollDownY = MzPointer.y; MzScrollStartY = MzScrollTgt[slot]; MzDragged = false;
            }
            return total;
        }
        public static void MzPressTint(float x, float y, float w, float h)
        {
            var e = Event.current;
            if (e == null || MzUiPaint) return;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && MzPressValid && new Rect(x, y, w, h).Contains(MzPointer))
            {
                MzTint(MzMenuAccent.r, MzMenuAccent.g, MzMenuAccent.b, .12f * MzOpenAnim);
                MzFill(x, y, w, h, 8f);
            }
        }
        public static void MzDrawControl(int ci, float x, float y, float w, bool inert)
        {
            string id = MzCtrlIds[ci];
            int type = MzCtrlTypes[ci];
            string label = MzUiText(MzCtrlLabels[ci]);
            float a = MzOpenAnim * MzTabFade;
            if (type == UI_TOGGLE)
            {
                bool on = MzCtrlGetBool(id);
                MzUiCardAnim(x, y, w, 46f, on ? 1f : 0f, label, null);
                if (!inert) { MzPressTint(x, y, w, 46f); if (MzTap(x, y, w, 46f)) MzCtrlSetBool(id, !on); }
                return;
            }
            if (type == UI_SLIDER)
            {
                float mn = MzCtrlMinF[ci], mx = MzCtrlMaxF[ci];
                if (id == "aim.fov_size") mx = MzFovMaximum();
                float v = MzCtrlGetFloat(id);
                MzCardShell(x, y, w, 60f, false, 11f);
                MzTintCol(MzColText(a)); MzText(x + 14f, y + 7f, w - 110f, label);
                string unit = MzCtrlUnits[ci];
                string valTxt = ((int)(v + .5f)).ToString() + (unit.Length > 0 ? " " + unit : "");
                MzValueBadge(x + w - 84f, y + 9f, 70f, valTxt);
                float tx = x + 14f, tw = w - 28f, ty = y + 42f;
                var e = Event.current;
                if (!inert && e != null && e.type == EventType.MouseDown && new Rect(tx - 6f, ty - 14f, tw + 12f, 28f).Contains(MzPointer)) { MzDragMode = 20; MzSliderActiveId = id; }
                if (!inert && MzDragMode == 20 && MzSliderActiveId == id && e != null && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
                {
                    float frac = Mathf.Clamp((MzPointer.x - tx) / tw, 0f, 1f);
                    float nv = mn + frac * (mx - mn);
                    MzCtrlSetFloatLive(id, nv);
                    if (e.type == EventType.MouseUp) { MzDragMode = 0; MzSliderActiveId = null; MzCtrlSetFloat(id, nv); }
                    e.Use();
                }
                float fill = tw * Mathf.Clamp((v - mn) / (mx - mn), 0f, 1f);
                MzTrack(tx, ty - 2.5f, tw, fill, MzMenuAccent.r, MzMenuAccent.g, MzMenuAccent.b);
                MzKnob(tx + fill, ty, MzMenuAccent.r, MzMenuAccent.g, MzMenuAccent.b);
                return;
            }
            if (type == UI_SEGMENT)
            {
                int sel = MzCtrlGetIndex(id);
                int cnt = MzOptionCount(MzCtrlOptions[ci]);
                if (cnt < 1) cnt = 1;
                MzCardShell(x, y, w, 56f, false, 11f);
                MzTintCol(MzColText(a)); MzText(x + 14f, y + 6f, 200f, label);
                MzTintCol(MzColSidebar(a)); MzFill(x + 182f, y + 12f, w - 196f, 32f, 8f);
                float segW = (w - 204f) / cnt;
                for (int i = 0; i < cnt; i++)
                {
                    float sx = x + 186f + i * segW;
                    if (i == sel) { MzAccent(a); MzFill(sx, y + 15f, segW - 2f, 26f, 6f); }
                    MzTintCol(i == sel ? new Color(1, 1, 1, a) : MzColMuted(a));
                    MzSmallCenter(sx, y + 18f, segW - 2f, 20f, MzUiText(MzOptionAt(MzCtrlOptions[ci], i)));
                    if (!inert && MzTap(sx, y + 14f, segW - 2f, 28f) && sel != i) MzCtrlSetIndex(id, i);
                }
                return;
            }
            if (type == UI_DROPDOWN)
            {
                int sel = MzCtrlGetIndex(id);
                MzCardShell(x, y, w, 56f, false, 11f);
                MzTintCol(MzColMuted(a)); MzText(x + 14f, y + 6f, w - 28f, label);
                Color ddBg = MzColSidebar(a);
                MzTintCol(ddBg); MzFill(x + 14f, y + 26f, w - 28f, 24f, 6f);
                MzTintCol(MzColText(a)); MzText(x + 24f, y + 30f, w - 60f, MzUiText(MzCtrlIndexLabel(id, sel)));
                float cxp = x + w - 34f, cyp = y + 38f;
                MzTintCol(MzColMuted(a)); MzLine(cxp, cyp - 3f, cxp + 5f, cyp + 2f, 2f); MzLine(cxp + 5f, cyp + 2f, cxp + 10f, cyp - 3f, 2f);
                if (!inert && MzTap(x + 14f, y + 26f, w - 28f, 24f)) { MzPopupCtrlId = id; MzPopupAnim = MzReduceMotion ? 1f : 0f; MzPopupRect = new Rect(x + 14f, y + 52f, w - 28f, 0f); }
                return;
            }
            if (type == UI_COLOR)
            {
                MzCardShell(x, y, w, 46f, MzColorEditorOpen, 11f);
                MzTintCol(MzColText(a)); MzText(x + 14f, y + 13f, 200f, label);
                Color cur = MzSelectedColor();
                MzTint(cur.r, cur.g, cur.b, a); MzFill(x + w - 58f, y + 11f, 40f, 24f, 6f);
                MzBorder(x + w - 58f, y + 11f, 40f, 24f, 6f, MzColBorderStrong(a));
                if (!inert && MzTap(x, y, w, 46f)) MzColorEditorOpen = !MzColorEditorOpen;
                if (MzColorEditorOpen) MzDrawColorEditor(x, y + 46f, w);
                return;
            }
            if (type == UI_BUTTON)
            {
                bool primary = id == "set.save_config";
                bool danger = id == "set.reset" || id == "set.sign_out";
                MzCardShell(x, y, w, 42f, primary, 11f);
                if (primary) { MzAccent(a); MzFill(x + 2f, y + 2f, w - 4f, 38f, 9f); }
                if (danger) { MzTint(.973f, .443f, .443f, .14f * a); MzFill(x + 2f, y + 2f, w - 4f, 38f, 9f); }
                if (!inert) MzPressTint(x, y, w, 42f);
                MzTintCol(primary ? new Color(1, 1, 1, a) : (danger ? new Color(.92f, .38f, .38f, a) : MzColText(a)));
                MzCenter(x, y + 8f, w, 26f, label);
                if (!inert && MzTap(x, y, w, 42f)) MzUiAction(id);
                return;
            }
            // UI_LABEL dynamic info rows
            MzCardShell(x, y, w, MzControlHeight(ci), false, 11f);
            MzTintCol(MzColText(a)); MzText(x + 14f, y + 7f, w - 28f, label);
            string sub = "";
            if (id == "set.trigger_info") sub = MzTriggerFingers().ToString() + "-finger tap x" + MzTriggerTaps().ToString() + " (server configured)";
            else if (id == "set.license_info") sub = MzLicenseStateTitle() + "  ·  " + (MzAuthorized() ? MzExpiryDisplay() : "Locked") + "  ·  Device " + MzMaskedDevice();
            else if (id == "set.diagnostics") sub = "UI errors caught: " + MzUiCaughtErrors + "  ·  Layout " + (MzRtLayoutFromServer ? "server v" + MzRemoteLayoutVersion : "built-in");
            MzTintCol(MzColMuted(a)); MzSubText(x + 14f, y + 27f, w - 28f, sub);
            if (id == "set.license_info") { MzTintCol(MzColMuted(a)); MzSubText(x + 14f, y + 45f, w - 28f, "Key " + MzMaskedLicense()); }
        }
        public static string MzMaskedDevice()
        {
            string d = MzDeviceId();
            if (d == null || d.Length < 8) return "—";
            return d.Substring(0, 8) + "…";
        }
        public static Rect MzPopupRect;
        public static void MzCtrlSetFloatLive(string id, float v)
        {
            // Live drag updates: apply to the running value only. Legacy
            // persistence happens on release via MzCtrlSetFloat.
            if (id == "aim.fov_size") MzFov = Mathf.Clamp(v, 20f, MzFovMaximum());
            else if (id == "aim.range") { MzRange = Mathf.Clamp(v, 50f, 300f); MzNextEsp = 0; }
            else if (id == "aim.headshot_rate") MzHeadChance = Mathf.Clamp((float)Math.Round((double)v), 0f, 100f);
            else if (id == "aim.smooth") MzSmoothVal = (int)Mathf.Clamp(v, 0f, 100f);
            else if (id == "aim.head_offset") MzHeadOffsetVal = Mathf.Clamp(v, 0f, 15f) / 100f;
            else if (id == "misc.auto_delay") MzAutoDelayMs = (int)Mathf.Clamp(v, 0f, 500f);
            else if (id == "vis.esp_range") { MzEspRange = Mathf.Clamp(v, 30f, 300f); MzNextEsp = 0; }
            else if (id == "set.opacity") MzGlassOpacity = Mathf.Clamp(v, 60f, 100f) / 100f;
        }
        public static void MzDrawColorEditor(float x, float y, float w)
        {
            float a = MzOpenAnim * MzTabFade;
            MzCardShell(x, y, w, 150f, false, 11f);
            // Target segmented: Menu / FOV
            MzTintCol(MzColSidebar(a)); MzFill(x + 12f, y + 10f, 240f, 28f, 7f);
            for (int i = 0; i < 2; i++)
            {
                float sx = x + 14f + i * 118f;
                bool sel = MzColorTargetUi == i;
                if (sel) { MzAccent(a); MzFill(sx, y + 13f, 114f, 22f, 5f); }
                MzTintCol(sel ? new Color(1, 1, 1, a) : MzColMuted(a));
                MzSmallCenter(sx, y + 16f, 114f, 20f, i == 0 ? "Menu Color" : "FOV Color");
                if (MzTap(sx, y + 12f, 114f, 24f)) { MzColorTargetUi = i; MzColorTarget = i; }
            }
            Color chosen = MzSelectedColor();
            MzValueBadge(x + w - 92f, y + 12f, 80f, "#" + MzColorHex(chosen));
            if (MzPalette == null) MzAppearanceInit();
            for (int i = 0; i < 12; i++)
            {
                float px = x + 14f + (i % 6) * 44f, py = y + 48f + (i / 6) * 27f;
                Color c = MzPalette[i];
                if (Math.Abs(chosen.r - c.r) < .01f && Math.Abs(chosen.g - c.g) < .01f && Math.Abs(chosen.b - c.b) < .01f) { MzTint(1, 1, 1, .95f * a); MzFill(px - 2f, py - 2f, 38f, 24f, 7f); }
                MzTint(c.r, c.g, c.b, a); MzFill(px, py, 34f, 20f, 6f);
                if (MzTap(px - 2f, py - 2f, 38f, 24f)) { MzSetColor(c, true); MzMarkDirty(); }
            }
            MzColorSliderRow(0, x + 14f, y + 108f, "R");
            MzColorSliderRow(1, x + 150f, y + 108f, "G");
            MzColorSliderRow(2, x + 286f, y + 108f, "B");
        }
        public static void MzColorSliderRow(int channel, float x, float y, string label)
        {
            Color c = MzSelectedColor();
            float value = channel == 0 ? c.r : (channel == 1 ? c.g : c.b);
            float a = MzOpenAnim * MzTabFade;
            MzTintCol(MzColMuted(a)); MzSmall(x, y, 56f, label + " " + ((int)(value * 255f)).ToString());
            var e = Event.current;
            int mode = 21 + channel;
            float tw = 120f;
            if (e != null && e.type == EventType.MouseDown && new Rect(x + 40f, y - 3f, tw + 8f, 26f).Contains(MzPointer)) { MzDragMode = mode; e.Use(); }
            if (MzDragMode == mode && e != null && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                value = Mathf.Clamp((MzPointer.x - x - 40f) / tw, 0f, 1f);
                if (channel == 0) c.r = value; else if (channel == 1) c.g = value; else c.b = value;
                bool save = e.type == EventType.MouseUp;
                MzSetColor(c, save);
                if (save) { MzDragMode = 0; MzMarkDirty(); }
                e.Use();
            }
            float cr = channel == 0 ? .96f : .36f, cg = channel == 1 ? .85f : .36f, cb = channel == 2 ? 1f : .36f;
            MzTintCol(MzColBorderStrong(a)); MzFill(x + 40f, y + 7f, tw, 5f, 2.5f);
            MzTint(cr, cg, cb, a); MzFill(x + 40f, y + 7f, tw * value, 5f, 2.5f);
            MzTint(1, 1, 1, a); MzFill(x + 40f + tw * value - 6f, y + 3.5f, 12f, 12f, 6f);
        }
        public static void MzUiAction(string id)
        {
            if (id == "set.save_config") { MzUiSaveConfig(); return; }
            if (id == "set.config_export") { MzConfigExport(); return; }
            if (id == "set.config_import") { MzOpenConfirm("Import configuration?", "This reads a config code from your clipboard and replaces current values. Nothing is kept until you tap Save.", "Import", "import"); return; }
            if (id == "set.change_key") { MzBeginCredentials(); return; }
            if (id == "set.support") { MzOpenFeedback(); return; }
            if (id == "set.sign_out") { MzOpenConfirm("Sign out?", "Your license key will be removed from this device.", "Sign Out", "signout"); return; }
            if (id == "set.reset") { MzOpenConfirm("Reset all menu settings?", "Appearance and control values return to defaults. Your license and account stay untouched.", "Reset", "reset"); return; }
        }
        public static void MzDrawPopup(float panelX, float panelY, float panelW, float panelH)
        {
            MzPopupAnim = MzAnim(MzPopupAnim, MzPopupCtrlId != null ? 1f : 0f, Time.unscaledDeltaTime);
            if (MzPopupCtrlId == null && MzPopupAnim < .02f) return;
            int ci = MzCtrlIndex(MzPopupCtrlId);
            if (ci < 0) { MzPopupCtrlId = null; return; }
            int cnt = MzOptionCount(MzCtrlOptions[ci]);
            float bh = (cnt * 36f + 10f) * MzPopupAnim;
            var e = Event.current;
            // Tap outside closes (rows are inert while popup is open).
            if (e != null && e.type == EventType.MouseUp && MzPopupCtrlId != null && !new Rect(MzPopupRect.x, MzPopupRect.y, MzPopupRect.width, (cnt * 36f + 10f)).Contains(MzPointer)) { MzPopupCtrlId = null; return; }
            MzTint(0, 0, 0, .35f * MzOpenAnim * MzPopupAnim); MzFill(panelX, panelY, panelW, panelH, 6f);
            MzTintCol(MzColSurface(.98f * MzOpenAnim)); MzFill(MzPopupRect.x, MzPopupRect.y, MzPopupRect.width, bh, 8f);
            MzBorder(MzPopupRect.x, MzPopupRect.y, MzPopupRect.width, bh, 8f, MzColBorderStrong(MzOpenAnim));
            int sel = MzCtrlGetIndex(MzPopupCtrlId);
            for (int i = 0; i < cnt; i++)
            {
                float oy = MzPopupRect.y + 5f + i * 36f;
                if (oy + 36f > MzPopupRect.y + bh) break;
                if (i == sel) { MzAccent(.16f * MzOpenAnim); MzFill(MzPopupRect.x + 4f, oy, MzPopupRect.width - 8f, 32f, 6f); }
                MzTintCol(MzColText(MzOpenAnim)); MzText(MzPopupRect.x + 14f, oy + 7f, MzPopupRect.width - 28f, MzUiText(MzOptionAt(MzCtrlOptions[ci], i)));
                if (MzPopupAnim > .8f && MzTap(MzPopupRect.x + 4f, oy, MzPopupRect.width - 8f, 32f) && sel != i) { MzCtrlSetIndex(MzPopupCtrlId, i); MzPopupCtrlId = null; return; }
            }
        }
        public static void MzDrawDialog(float panelX, float panelY, float panelW, float panelH)
        {
            MzDialogAnim = MzAnim(MzDialogAnim, MzDialogOpen ? 1f : 0f, Time.unscaledDeltaTime);
            if (!MzDialogOpen && MzDialogAnim < .02f) return;
            float a = MzDialogAnim;
            MzTint(0, 0, 0, .45f * a * MzOpenAnim); MzFill(panelX, panelY, panelW, panelH, 6f);
            float cw = 380f, ch = 186f, cx = panelX + (panelW - cw) / 2f, cy = panelY + (panelH - ch) / 2f;
            MzTintCol(MzColSurface(.98f * MzOpenAnim)); MzFill(cx, cy, cw, ch, 12f);
            MzBorder(cx, cy, cw, ch, 12f, MzColBorderStrong(MzOpenAnim * a));
            MzTintCol(MzColText(a)); MzHeaderText(cx + 20f, cy + 16f, cw - 40f, MzUiText(MzDialogTitle));
            MzTintCol(MzColMuted(a)); MzMessage(cx + 20f, cy + 48f, cw - 40f, 64f, MzUiText(MzDialogBody));
            float bw = (cw - 52f) / 2f;
            MzCardShell(cx + 16f, cy + ch - 54f, bw, 38f, false, 9f);
            MzTintCol(MzColText(a)); MzCenter(cx + 16f, cy + ch - 54f, bw, 38f, MzUiText("Cancel"));
            if (MzTap(cx + 16f, cy + ch - 54f, bw, 38f)) { MzDialogOpen = false; return; }
            MzAccent(a); MzFill(cx + 36f + bw, cy + ch - 54f, bw, 38f, 9f);
            MzTint(1, 1, 1, a); MzCenter(cx + 36f + bw, cy + ch - 54f, bw, 38f, MzUiText(MzDialogConfirm));
            if (MzTap(cx + 36f + bw, cy + ch - 54f, bw, 38f)) { string act = MzDialogAction; MzDialogOpen = false; MzDialogDispatch(act); }
        }
        public static void MzDrawToast(float centerX, float topY)
        {
            if (MzToastMsg == null) return;
            float left = MzToastUntil - Time.realtimeSinceStartup;
            if (left <= 0f) { MzToastMsg = null; return; }
            float a = left < .5f ? left * 2f : 1f;
            float w = 340f;
            float x = centerX - w / 2f;
            MzTint(0, 0, 0, .55f * a); MzFill(x, topY, w, 30f, 8f);
            MzTintCol(MzColSurface(.97f * a)); MzFill(x, topY, w, 30f, 8f);
            MzBorder(x, topY, w, 30f, 8f, MzColBorderStrong(a));
            MzTintCol(MzColText(a)); MzSmallCenter(x, topY + 5f, w, 20f, MzUiText(MzToastMsg));
        }
    }
}
