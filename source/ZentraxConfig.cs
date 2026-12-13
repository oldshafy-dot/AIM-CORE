using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using SimpleJSON;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static string MzConfigStatus;
        public static string MzBuildVersion="0.0.4";
        public static string MzBuildDate="2026-12-10";
        public static bool MzUiDirty;
        public static bool MzUiLoading;
        public static string MzUiStateKey="gs.UiState.V2";

        public static void MzMarkDirty()
        {
            if(!MzUiLoading) MzUiDirty = true;
        }
        public static string MzConfigStatusText()
        {
            return !String.IsNullOrEmpty(MzConfigStatus)?MzConfigStatus:"Copy setup or paste a code to apply";
        }
        static string MzFmtNum(float v)
        {
            float r = (float)(Math.Round((double)v * 100.0) / 100.0);
            return r.ToString("0.##", CultureInfo.InvariantCulture);
        }
        // Build the versioned state blob (also used for export codes).
        public static string MzBuildStateJson(int version)
        {
            if(MzCtrlIds==null) MzUiRegistryInit();
            var sb = new StringBuilder();
            sb.Append("{\"v\":").Append(version.ToString());
            sb.Append(",\"vals\":{");
            bool first = true;
            for(int i=0;i<MzCtrlCount;i++)
            {
                string id = MzCtrlIds[i];
                string val = null;
                if(MzCtrlTypes[i]==UI_TOGGLE) val = MzCtrlGetBool(id) ? "1" : "0";
                else if(MzCtrlTypes[i]==UI_SLIDER) val = MzFmtNum(MzCtrlGetFloat(id));
                else if(MzCtrlTypes[i]==UI_SEGMENT || MzCtrlTypes[i]==UI_DROPDOWN) val = MzCtrlGetIndex(id).ToString();
                else continue;
                if(!first) sb.Append(",");
                first = false;
                sb.Append(MzPhpJsonString(id)).Append(":").Append(val);
            }
            sb.Append("},\"reduce\":").Append(MzReduceMotion?"1":"0");
            sb.Append(",\"accent\":").Append(MzPhpJsonString(MzColorHex(MzMenuAccent)));
            sb.Append(",\"fovcolor\":").Append(MzColorHex(MzFovColor));
            sb.Append("}");
            return sb.ToString();
        }
        // Legacy PlayerPrefs keys, so a downgrade to older builds keeps settings.
        public static void MzWriteLegacyPrefs()
        {
            try{
                MzSaveCoreSettings();
                PlayerPrefs.SetString("gs.HeadChance.V1", ((int)(MzHeadChance + .5f)).ToString());
                PlayerPrefs.SetString("gs.ESP.Range.V1", ((int)MzEspRange).ToString());
                PlayerPrefs.SetString("gs.EnemyCount.V1", MzEnemyCounterEnabled ? "1" : "0");
                PlayerPrefs.SetString("gs.LineOrigin.V1", MzLineOrigin.ToString());
                PlayerPrefs.SetString("gs.Smooth", MzSmoothVal.ToString());
                PlayerPrefs.SetString("gs.HeadOffset", ((int)(MzHeadOffsetVal * 100f + .5f)).ToString());
                PlayerPrefs.SetString("gs.AutoDelay", MzAutoDelayMs.ToString());
                PlayerPrefs.SetString("gs.VisibilityCheck", MzVisibilityCheck ? "1" : "0");
                PlayerPrefs.SetString("gs.TargetMode.V1", MzGetTargetMode().ToString());
                PlayerPrefs.SetString("gs.ThemeMode.V1", MzThemeMode.ToString());
                PlayerPrefs.SetString("gs.Glass.Density.V1", ((int)(MzGlassOpacity * 100f + .5f)).ToString());
                PlayerPrefs.SetString("gs.Color.UI", MzColorHex(MzMenuAccent));
                PlayerPrefs.SetString("gs.Color.FOV", MzColorHex(MzFovColor));
                PlayerPrefs.SetString("gs.ReduceMotion", MzReduceMotion ? "1" : "0");
            }catch(Exception){ MzUiCaughtErrors++; }
        }
        // Save Current Configuration: persist the full versioned snapshot.
        public static void MzUiSaveConfig()
        {
            try{
                string blob = MzBuildStateJson(2);
                PlayerPrefs.SetString(MzUiStateKey, blob);
                MzWriteLegacyPrefs();
                MzUiDirty = false;
                MzConfigStatus = "Configuration saved";
                MzToast("Configuration saved", true, 3.5f);
            }catch(Exception){ MzUiCaughtErrors++; MzToast("Save failed — please retry", false, 4f); }
        }
        // Load the versioned snapshot on launch. Anything invalid falls back
        // to the already-loaded legacy/default values without crashing.
        public static void MzUiLoadConfig()
        {
            try{
                string blob = "";
                try { blob = PlayerPrefs.GetString(MzUiStateKey, ""); } catch (Exception) {}
                if (String.IsNullOrEmpty(blob))
                {
                    try { MzReduceMotion = PlayerPrefs.GetString("gs.ReduceMotion", "") == "1"; } catch (Exception) {}
                    return;
                }
                var node = JSONNode.Parse(blob);
                if (node == null || MzMissing(node) || MzMissing(node["vals"])) return;
                if (MzNodeInt(node, "v", 0) != 2) return;
                MzUiLoading = true;
                MzReduceMotion = MzNodeInt(node, "reduce", 0) != 0;
                MzApplyValsNode(node["vals"]);
                string acc = MzNodeString(node, "accent", "");
                if (acc.Length == 6) { int n = Convert.ToInt32(acc, 16); MzMenuAccent = new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f); }
                string fc = MzNodeString(node, "fovcolor", "");
                if (fc.Length == 6) { int n = Convert.ToInt32(fc, 16); MzFovColor = new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f); }
                MzUiLoading = false;
                MzUiDirty = false;
            }catch(Exception){ MzUiLoading = false; MzUiCaughtErrors++; }
        }
        static void MzApplyValsNode(JSONNode vals)
        {
            if (vals == null || MzMissing(vals) || !vals.IsObject) return;
            if (MzCtrlIds == null) MzUiRegistryInit();
            for(int i=0;i<MzCtrlCount;i++)
            {
                string id = MzCtrlIds[i];
                var node = vals[id];
                if (MzMissing(node)) continue;
                try{
                    if(MzCtrlTypes[i]==UI_TOGGLE) MzCtrlSetBool(id, node.AsInt != 0);
                    else if(MzCtrlTypes[i]==UI_SLIDER) MzCtrlSetFloat(id, (float)node.AsDouble);
                    else if(MzCtrlTypes[i]==UI_SEGMENT || MzCtrlTypes[i]==UI_DROPDOWN) MzCtrlSetIndex(id, node.AsInt);
                }catch(Exception){ MzUiCaughtErrors++; }
            }
        }
        // Defaults per control (first-run values, identical to legacy defaults).
        public static bool MzCtrlDefaultBool(string id)
        {
            if (id == "vis.esp_master" || id == "vis.box" || id == "vis.name" || id == "vis.health" || id == "vis.distance" || id == "vis.enemy_count" || id == "vis.indicators" || id == "aim.visibility") return true;
            return false;
        }
        public static float MzCtrlDefaultFloat(string id)
        {
            if (id == "aim.fov_size") return 150f;
            if (id == "aim.range") return 300f;
            if (id == "aim.headshot_rate") return 100f;
            if (id == "aim.head_offset") return 6f;
            if (id == "misc.auto_delay") return 0f;
            if (id == "vis.esp_range") return 300f;
            if (id == "set.opacity") return 96f;
            return 0f;
        }
        public static int MzCtrlDefaultIndex(string id)
        {
            if (id == "vis.line_origin") return 2;
            if (id == "set.menu_size") return 1;
            return 0;
        }
        // Reset All Menu Settings: interface preferences only. License key,
        // device id and unrelated data are never touched.
        public static void MzUiResetAll()
        {
            try{
                MzUiLoading = true;
                if(MzCtrlIds==null) MzUiRegistryInit();
                for(int i=0;i<MzCtrlCount;i++)
                {
                    string id = MzCtrlIds[i];
                    if(MzCtrlTypes[i]==UI_TOGGLE) MzCtrlSetBool(id, MzCtrlDefaultBool(id));
                    else if(MzCtrlTypes[i]==UI_SLIDER) MzCtrlSetFloat(id, MzCtrlDefaultFloat(id));
                    else if(MzCtrlTypes[i]==UI_SEGMENT || MzCtrlTypes[i]==UI_DROPDOWN) MzCtrlSetIndex(id, MzCtrlDefaultIndex(id));
                }
                // Theme/colors back to first-run defaults.
                MzSetThemeMode(0);
                if(MzPalette!=null){ MzMenuAccent = MzPalette[0]; }
                MzFovColor = new Color(1,1,1,1);
                try{ PlayerPrefs.DeleteKey(MzUiStateKey); }catch(Exception){}
                MzWriteLegacyPrefs();
                MzResetAim();
                MzNextEsp = 0;
                MzUiLoading = false;
                MzUiDirty = false;
                MzConfigStatus = "Menu settings reset to defaults";
                MzToast("Menu settings reset to defaults", true, 4f);
            }catch(Exception){ MzUiLoading = false; MzUiCaughtErrors++; MzToast("Reset failed — please retry", false, 4f); }
        }
        // Export: complete v2 state as a clipboard code.
        public static void MzConfigExport()
        {
            try{
                string json = MzBuildStateJson(2);
                GUIUtility.systemCopyBuffer = "ZTXCFG2:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
                MzConfigStatus = "Config copied — paste on other device";
                MzToast("Config copied to clipboard", true, 3.5f);
            }catch(Exception){ MzUiCaughtErrors++; MzToast("Export failed", false, 3.5f); }
        }
        // Import (called after confirmation dialog). Accepts v2 codes and
        // legacy v1 codes. Marks dirty: nothing persists until Save.
        public static void MzConfigImportApply()
        {
            try{
                string clip = GUIUtility.systemCopyBuffer ?? "";
                clip = clip.Trim();
                bool hadPrefix = clip.StartsWith("ZTXCFG1:") || clip.StartsWith("ZTXCFG2:");
                if(hadPrefix) clip = Encoding.UTF8.GetString(Convert.FromBase64String(clip.Substring(8).Trim()));
                JSONNode node = JSONNode.Parse(clip);
                if(node==null||MzMissing(node)||!node.IsObject){ MzToast("No valid config in clipboard", false, 4f); return; }
                int v = MzNodeInt(node, "v", 0);
                MzUiLoading = true;
                if(v == 2 && !MzMissing(node["vals"]))
                {
                    MzApplyValsNode(node["vals"]);
                    string acc = MzNodeString(node, "accent", "");
                    if (acc.Length == 6) { int n = Convert.ToInt32(acc, 16); MzMenuAccent = new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f); }
                    string fc = MzNodeString(node, "fovcolor", "");
                    if (fc.Length == 6) { int n = Convert.ToInt32(fc, 16); MzFovColor = new Color(((n >> 16) & 255) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, 1f); }
                }
                else if(v == 1)
                {
                    int mask = MzNodeInt(node, "sw", 0);
                    if(MzSwitch!=null) for(int i=0;i<16;i++) MzSwitch[i] = (mask & (1 << i)) != 0;
                    MzFov = Mathf.Clamp(MzNodeInt(node, "fov", 150), 20, 480);
                    MzRange = Mathf.Clamp(MzNodeInt(node, "range", 300), 50, 300);
                    MzEspRange = Mathf.Clamp(MzNodeInt(node, "espRange", 300), 30, 300);
                    MzHeadChance = Mathf.Clamp(MzNodeInt(node, "headChance", 100), 0, 100);
                    MzTargetPart = Mathf.Clamp(MzNodeInt(node, "targetPart", 0), 0, 2);
                    MzAimNeck = MzTargetPart == 1;
                    MzSetTargetMode(MzNodeInt(node, "targetMode", 0));
                    MzLineOrigin = Mathf.Clamp(MzNodeInt(node, "lineOrigin", 2), 0, 2);
                    MzEnemyCounterEnabled = MzNodeInt(node, "enemyCount", 1) != 0;
                    MzSetVisibilityCheck(MzNodeInt(node, "vis", 1) != 0);
                    MzSmoothVal = Mathf.Clamp(MzNodeInt(node, "smooth", 0), 0, 100);
                    MzHeadOffsetVal = Mathf.Clamp(MzNodeInt(node, "offsetCm", 6), 0, 15) / 100f;
                    MzAutoDelayMs = Mathf.Clamp(MzNodeInt(node, "autoDelay", 0), 0, 500);
                }
                else { MzUiLoading = false; MzToast("Invalid config code", false, 4f); return; }
                MzUiLoading = false;
                MzResetAim();
                MzNextEsp = 0;
                MzUiDirty = true;
                MzConfigStatus = "Config imported — press Save to keep";
                MzToast("Config imported — press Save to keep", true, 4f);
            }catch(Exception){ MzUiLoading = false; MzUiCaughtErrors++; MzToast("Import failed — invalid code", false, 4f); }
        }
        // Backwards-compatible entry point (legacy IMPORT badge).
        public static void MzConfigImport()
        {
            MzConfigImportApply();
        }
        // One-time migration of preference keys from the old branded names
        // ("Zentrax.*"/"ZTXC.*") to neutral ones ("gs.*"/"gc."). Values are
        // copied verbatim (device id and license key included), old keys
        // deleted. Runs before any preference is read on startup.
        public static void MzMigratePrefs()
        {
            try{
                string[] oldKeys = new string[]{
                    "Zentrax.AutoDelay","Zentrax.Color.ESP","Zentrax.Color.FOV","Zentrax.Color.HP","Zentrax.Color.UI",
                    "Zentrax.DeviceId.V2","Zentrax.ESP.Range.V1","Zentrax.EnemyCount.V1","Zentrax.Glass.Density.V1",
                    "Zentrax.HeadChance.V1","Zentrax.HeadOffset","Zentrax.Language.V1","Zentrax.LayoutJson",
                    "Zentrax.LayoutVersion","Zentrax.LicenseKey.V2","Zentrax.LineOrigin.V1","Zentrax.MenuMode",
                    "Zentrax.MenuSize","Zentrax.ReduceMotion","Zentrax.Smooth","Zentrax.TargetMode.V1",
                    "Zentrax.ThemeMode.V1","Zentrax.TriggerFingers","Zentrax.TriggerTaps","Zentrax.UiState.V2",
                    "Zentrax.VisibilityCheck","ZTXC.Fov","ZTXC.Range","ZTXC.RunSpeed","ZTXC.Target"
                };
                for(int i=0;i<oldKeys.Length;i++) MzMigrateOneKey(oldKeys[i]);
                for(int i=0;i<16;i++) MzMigrateOneKey("ZTXC.Switch." + i.ToString());
            }catch(Exception){ MzUiCaughtErrors++; }
        }
        static void MzMigrateOneKey(string oldKey)
        {
            string newKey = oldKey.StartsWith("Zentrax.") ? "gs." + oldKey.Substring(8) : "gc." + oldKey.Substring(5);
            string oldVal = PlayerPrefs.GetString(oldKey, "");
            if (oldVal.Length == 0) return;
            if (PlayerPrefs.GetString(newKey, "").Length == 0) PlayerPrefs.SetString(newKey, oldVal);
            PlayerPrefs.DeleteKey(oldKey);
        }
    }
}
