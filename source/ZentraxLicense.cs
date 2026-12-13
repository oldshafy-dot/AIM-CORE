using System;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;

namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        // ALL fields and methods MUST start with "Mz" (required by CompilerHost.cs ZentraxConfigure!)
        private static readonly string MzZtxAuthEndpoint = "https://vip.zentrax.in/api/auth.php";
        private static readonly string MzZtxRsaModulusBase64 = "r1ToU9LuZDpeoUgAWmDglHEsXSl/Bjj5LmipBhGYy89IQu8dHkWddmygIOmnjZi1rZtaAEjS+spuGk7iIibKxJr3ze5puQvPDmdUa3BY4MSiaqDvHzHw/AdIrCKeJ2DhefqYI0TKJ1LTUVQRyWqdODtXEwYMzRSjdrL9jP+iaYGvczQ5HqIcmnfhbFywCOY5Jv2yi9ut2KolmGqYcQNQs58k8vhoh8waPR/7EyEw8WpI4vG2dfZk1nD2SfPfLUUfzHNzIlZdQj9Sy19FgIMbRI8qaXfei3efVGHhOCKY7K2nbb8w27xoXE/+7elRM9lYSg9SNBjS2af/w9lSK/330Q==";

        private static readonly string MzLicensePrefsKey = "gs.LicenseKey.V2";
        private static readonly string MzDevicePrefsKey  = "gs.DeviceId.V2";

        // Auth state
        public static string MzLicenseKey;
        public static string MzLicenseMessage;
        public static bool MzLicenseValid;
        public static bool MzLicenseEverActive;
        public static bool MzAutoOpenedOnce;
        public static DateTime MzExpiryUtc;
        public static float MzLeaseDeadline;
        public static float MzLastValidation;
        public static float MzNextRefresh;
        public static float MzHeartbeatInterval;

        // Server-controlled remote feature kill-switch bitmask
        // 1=aimbot, 2=silent_aim, 4=aimkill, 8=esp_visuals, 16=auto_fire, 32=weapon_features, 64=misc_speed
        public static int MzFeatureMask;
        public static bool MzFeatureMaskKnown;

        // License state machine: none|verifying|active|maintenance|paused|
        // expired|invalid|banned|device_limit|device_mismatch|rate_limited|
        // offline|error|session_expired
        public static string MzLicenseState = "none";
        public static float MzRetryAt;
        public static int MzFailCount;
        public static bool MzClipboardProbed;
        public static string MzServerKid = "";
        public static int MzRemoteLayoutVersion;
        public static float MzServerMenuSizeFactor = 1f;
        public static bool MzServerMenuSizeSet;
        public static int MzServerTriggerFingers = -1, MzServerTriggerTaps = -1;
        public static string MzServerWatermark = "";

        // Request & input tracking
        public static UnityWebRequest MzRequest;
        public static int MzRequestStage;
        public static float MzRequestStarted;
        public static float MzLoginClipNext;
        public static string MzActiveNonce;
        public static string MzCachedDeviceId;
        public static TouchScreenKeyboard MzKeyboard;

        // RSA verifier cache (Mono.Math.BigInteger)
        public static Type MzBigType;
        public static ConstructorInfo MzBigCtor;
        public static MethodInfo MzBigModPow;
        public static MethodInfo MzBigGetBytes;
        public static object MzRsaMod;
        public static object MzRsaExp;
        public static byte[] MzModBytes;
        public static bool MzVerifierInitFlag;

        public const int FEAT_AIMBOT          = 1;
        public const int FEAT_SILENT_AIM      = 2;
        public const int FEAT_AIMKILL         = 4;
        public const int FEAT_ESP_VISUALS     = 8;
        public const int FEAT_AUTO_FIRE       = 16;
        public const int FEAT_WEAPON_FEATURES = 32;
        public const int FEAT_MISC_SPEED      = 64;
        public const int FEAT_FOV             = 128;
        public const int FEAT_TARGET_LINE     = 256;
        public const int FEAT_VISIBILITY      = 512;
        public const int FEAT_RECOIL          = 1024;
        public const int FEAT_AIMLAG          = 2048;
        public const int FEAT_HIDEANIM        = 4096;

        public static bool MzAuthorized()
        {
            if (!MzLicenseValid) return false;
            if (MzLeaseDeadline > 0f && Time.realtimeSinceStartup > MzLeaseDeadline)
            {
                MzLicenseValid = false;
                MzFeatureMask = 0;
                MzLicenseState = "session_expired";
                MzLicenseMessage = "Session expired — reconnecting...";
                MzRetryAt = Time.realtimeSinceStartup + 2f;
                MzRestoreSilent();
                MzResetAim();
                return false;
            }
            return true;
        }

        public static bool MzFeatureAllowed(int bit)
        {
            return MzAuthorized() && (MzFeatureMask & bit) != 0;
        }

        // kid = first 16 hex chars (upper) of SHA256(modulusBase64), matching the server.
        public static string MzExpectedKid()
        {
            try { return MzHash(MzZtxRsaModulusBase64).Substring(0, 16).ToUpperInvariant(); }
            catch (Exception) { return ""; }
        }

        public static float MzBackoffSeconds(int floorSeconds)
        {
            int shift = MzFailCount;
            if (shift > 6) shift = 6;
            int backoff = 1 << shift;
            if (backoff < 2) backoff = 2;
            if (backoff > 60) backoff = 60;
            return (float)Math.Max(floorSeconds, backoff);
        }

        // Transient failure (timeout/offline/rate-limit/maintenance/error):
        // keep the saved key and keep any live lease until it truly expires.
        public static void MzSoftFail(string state, string message, int retryFloorSeconds)
        {
            MzFailCount++;
            MzLicenseState = state;
            MzLicenseMessage = message;
            MzRetryAt = Time.realtimeSinceStartup + MzBackoffSeconds(retryFloorSeconds);
            if (!MzLicenseEverActive) MzOpen = true;
            if (MzLeaseDeadline > 0f && Time.realtimeSinceStartup > MzLeaseDeadline && MzLicenseValid)
            {
                MzLicenseValid = false;
                MzFeatureMask = 0;
                MzRestoreSilent();
                MzResetAim();
            }
        }

        // Definitive server verdict: never auto-retried in a tight loop.
        public static void MzHardReject(string state, string message, bool clearSaved)
        {
            MzLicenseValid = false;
            MzFeatureMask = 0;
            MzFeatureMaskKnown = true;
            MzLeaseDeadline = 0f;
            MzRetryAt = 0f;
            MzLicenseState = state;
            MzLicenseMessage = message;
            MzOpen = true;
            MzRestoreSilent();
            MzResetAim();
            if (clearSaved)
            {
                try { PlayerPrefs.DeleteKey(MzLicensePrefsKey); } catch (Exception) {}
                MzLicenseKey = null;
            }
        }

        // PHP json_encode-compatible string escaping (for the v2 ui hash).
        public static string MzPhpJsonString(string value)
        {
            if (value == null) value = "";
            var sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c == '\b') sb.Append("\\b");
                else if (c == '\f') sb.Append("\\f");
                else if (c < 32 || c > 126) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        public static string MzNodeString(JSONNode node, string key, string fallback)
        {
            try
            {
                if (node == null || MzMissing(node[key])) return fallback;
                return node[key].Value ?? fallback;
            }
            catch (Exception) { return fallback; }
        }

        public static int MzNodeInt(JSONNode node, string key, int fallback)
        {
            try
            {
                if (node == null || MzMissing(node[key])) return fallback;
                return (int)node[key].AsDouble;
            }
            catch (Exception) { return fallback; }
        }

        public static bool MzNodeBool(JSONNode node, string key, bool fallback)
        {
            try
            {
                if (node == null || MzMissing(node[key])) return fallback;
                return node[key].AsBool;
            }
            catch (Exception) { return fallback; }
        }

        // Rebuilds the server-side client_ui JSON (same key order as
        // Settings::clientUi) so its hash can be verified under sig2.
        public static string MzClientUiCanonical(JSONNode ui)
        {
            string size = MzNodeString(ui, "menu_size", "standard");
            int opacity = MzNodeInt(ui, "menu_opacity", 96);
            string accent = MzNodeString(ui, "accent", "#FF5A1F");
            bool minimize = MzNodeBool(ui, "minimize_icon", false);
            int fingers = MzNodeInt(ui, "trigger_fingers", 4);
            int taps = MzNodeInt(ui, "trigger_taps", 3);
            string language = MzNodeString(ui, "language", "en");
            bool showStatus = MzNodeBool(ui, "show_status", true);
            string watermark = MzNodeString(ui, "watermark", "");
            // The server's clientUi() also carries tab_* display names and
            // its ui_hash covers them; omitting them here made every v2
            // signature fail verification (extras were never trusted).
            // Values arrive already sanitised by the server; fallbacks here
            // must match Settings::clientUi() defaults exactly.
            string tabAimbot = MzNodeString(ui, "tab_aimbot", "Aimbot");
            string tabVisuals = MzNodeString(ui, "tab_visuals", "Visuals");
            string tabUtilities = MzNodeString(ui, "tab_utilities", "Misc");
            string tabAppearance = MzNodeString(ui, "tab_appearance", "Settings");
            string tabAccount = MzNodeString(ui, "tab_account", "Account");
            return "{\"menu_size\":" + MzPhpJsonString(size)
                 + ",\"menu_opacity\":" + opacity
                 + ",\"accent\":" + MzPhpJsonString(accent)
                 + ",\"minimize_icon\":" + (minimize ? "true" : "false")
                 + ",\"trigger_fingers\":" + fingers
                 + ",\"trigger_taps\":" + taps
                 + ",\"language\":" + MzPhpJsonString(language)
                 + ",\"show_status\":" + (showStatus ? "true" : "false")
                 + ",\"watermark\":" + MzPhpJsonString(watermark)
                 + ",\"tab_aimbot\":" + MzPhpJsonString(tabAimbot)
                 + ",\"tab_visuals\":" + MzPhpJsonString(tabVisuals)
                 + ",\"tab_utilities\":" + MzPhpJsonString(tabUtilities)
                 + ",\"tab_appearance\":" + MzPhpJsonString(tabAppearance)
                 + ",\"tab_account\":" + MzPhpJsonString(tabAccount) + "}";
        }

        public static void MzApplyClientUi(JSONNode ui)
        {
            try
            {
                if (ui == null || MzMissing(ui)) return;
                string size = MzNodeString(ui, "menu_size", "standard");
                MzServerMenuSizeFactor = size == "compact" ? .85f : size == "large" ? 1.15f : 1f;
                MzServerMenuSizeSet = true;
                // Server values are defaults for fresh installs. A value the
                // user customised locally (stored pref present) must not be
                // stomped on every heartbeat.
                int opacity = MzNodeInt(ui, "menu_opacity", 96);
                string localOpacity = "";
                try { localOpacity = PlayerPrefs.GetString("gs.Glass.Density.V1", ""); } catch (Exception) {}
                if (String.IsNullOrEmpty(localOpacity)) MzGlassOpacity = Mathf.Clamp(opacity, 60, 100) / 100f;
                string accent = MzNodeString(ui, "accent", "#6344F5");
                string localAccent = "";
                try { localAccent = PlayerPrefs.GetString("gs.Color.UI", ""); } catch (Exception) {}
                if (String.IsNullOrEmpty(localAccent) && accent.Length == 7 && accent[0] == '#')
                {
                    int r = Convert.ToInt32(accent.Substring(1, 2), 16);
                    int g = Convert.ToInt32(accent.Substring(3, 2), 16);
                    int b = Convert.ToInt32(accent.Substring(5, 2), 16);
                    MzMenuAccent = new Color(r / 255f, g / 255f, b / 255f, 1f);
                }
                MzServerTriggerFingers = MzNodeInt(ui, "trigger_fingers", 4);
                MzServerTriggerTaps = MzNodeInt(ui, "trigger_taps", 3);
                MzServerWatermark = MzNodeString(ui, "watermark", "");
                string language = MzNodeString(ui, "language", "en");
                try
                {
                    if (String.Equals(language, "en", StringComparison.OrdinalIgnoreCase)
                        && String.IsNullOrEmpty(PlayerPrefs.GetString("gs.Language.V1", "")))
                        MzSetLanguage(0);
                }
                catch (Exception) {}
            }
            catch (Exception) {}
        }

        public static bool MzClipboardPasteKey()
        {
            MzClipboardProbed = true;
            try
            {
                string clip = GUIUtility.systemCopyBuffer;
                if (String.IsNullOrEmpty(clip)) return false;
                string key = clip.Trim().ToUpperInvariant();
                // Take the first whitespace-delimited token (pastes often carry
                // surrounding chat text/newlines).
                for (int i = 0; i < key.Length; i++)
                {
                    if (key[i] == ' ' || key[i] == '\t' || key[i] == '\r' || key[i] == '\n')
                    {
                        key = key.Substring(0, i);
                        break;
                    }
                }
                if (!MzCredentialText(key, 6, 80)) return false;
                if (String.Equals(key, MzLicenseKey, StringComparison.Ordinal))
                {
                    // Same key as current: this path is reached from the
                    // explicit Paste & Verify button after a paused/device
                    // verdict, where the key is retained and must be
                    // re-verified instead of silently doing nothing.
                    MzLicenseState = "verifying";
                    MzLicenseMessage = "Verifying license...";
                    MzBeginRead(false);
                    return true;
                }
                MzLicenseKey = key;
                MzLicenseState = "verifying";
                MzLicenseMessage = "Key pasted from clipboard — verifying...";
                // Not persisted yet: the success path saves the key only
                // after the server authorises it.
                MzBeginRead(false);
                return true;
            }
            catch (Exception) { return false; }
        }

        public static string MzHash(string value)
        {
            if (value == null) value = "";
            byte[] bytes = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(value));
            var sb = new StringBuilder(64);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        public static string MzDeviceId()
        {
            if (!String.IsNullOrEmpty(MzCachedDeviceId)) return MzCachedDeviceId;
            string saved = "";
            try { saved = PlayerPrefs.GetString(MzDevicePrefsKey, ""); } catch (Exception) {}
            if (saved.Length == 64)
            {
                MzCachedDeviceId = saved;
                return MzCachedDeviceId;
            }
            string raw = "";
            try { raw = SystemInfo.deviceUniqueIdentifier ?? ""; } catch (Exception) {}
            if (String.IsNullOrEmpty(raw) || raw == "unknown") raw = Guid.NewGuid().ToString("N");
            MzCachedDeviceId = MzHash("ZTX-DEV-" + raw);
            try { PlayerPrefs.SetString(MzDevicePrefsKey, MzCachedDeviceId); } catch (Exception) {}
            return MzCachedDeviceId;
        }

        public static string MzGenerateNonce()
        {
            return MzHash(Guid.NewGuid().ToString("N") + "|" + DateTime.UtcNow.Ticks + "|" + Time.realtimeSinceStartup).Substring(0, 32);
        }

        public static bool MzInitVerifier()
        {
            if (MzVerifierInitFlag) return MzRsaMod != null;
            MzVerifierInitFlag = true;
            try
            {
                var type = Type.GetType("Mono.Math.BigInteger, mscorlib", false);
                if (type == null) return false;
                var ctor = type.GetConstructor(new Type[] { typeof(byte[]) });
                var modPow = type.GetMethod("ModPow", new Type[] { type, type });
                var getBytes = type.GetMethod("GetBytes", new Type[0]);
                if (ctor == null || modPow == null || getBytes == null) return false;

                byte[] modulus = Convert.FromBase64String(MzZtxRsaModulusBase64);
                if ((modulus.Length != 256 && modulus.Length != 384) || (modulus[0] & 0x80) == 0) return false;

                MzBigType = type;
                MzBigCtor = ctor;
                MzBigModPow = modPow;
                MzBigGetBytes = getBytes;
                MzModBytes = modulus;
                MzRsaMod = ctor.Invoke(new object[] { modulus });
                MzRsaExp = ctor.Invoke(new object[] { new byte[] { 1, 0, 1 } });
                return true;
            }
            catch (Exception)
            {
                MzRsaMod = null;
                return false;
            }
        }

        public static bool MzVerifyRsaSha256(string canonical, string sigBase64)
        {
            if (!MzInitVerifier() || String.IsNullOrEmpty(canonical) || String.IsNullOrEmpty(sigBase64))
                return false;
            try
            {
                int keyLen = MzModBytes.Length;
                byte[] sig = Convert.FromBase64String(sigBase64);
                if (sig.Length != keyLen) return false;

                // RFC 8017: reject signature >= modulus
                bool less = false;
                for (int i = 0; i < keyLen; i++)
                {
                    if (sig[i] < MzModBytes[i]) { less = true; break; }
                    if (sig[i] > MzModBytes[i]) return false;
                }
                if (!less) return false;

                object sBig = MzBigCtor.Invoke(new object[] { sig });
                object mBig = MzBigModPow.Invoke(sBig, new object[] { MzRsaExp, MzRsaMod });
                byte[] raw = (byte[])MzBigGetBytes.Invoke(mBig, new object[0]);
                if (raw == null || raw.Length > keyLen) return false;

                byte[] block = new byte[keyLen];
                Array.Copy(raw, 0, block, keyLen - raw.Length, raw.Length);

                // Strict EMSA-PKCS1-v1_5 SHA-256 check
                if (block[0] != 0x00 || block[1] != 0x01) return false;
                int separator = keyLen - 52;
                for (int i = 2; i < separator; i++) if (block[i] != 0xFF) return false;
                if (block[separator] != 0x00) return false;

                byte[] prefix = Convert.FromBase64String("MDEwDQYJYIZIAWUDBAIBBQAEIA==");
                for (int i = 0; i < prefix.Length; i++)
                    if (block[separator + 1 + i] != prefix[i]) return false;

                byte[] digest = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(canonical));
                int diff = 0;
                int hashOffset = keyLen - 32;
                for (int i = 0; i < 32; i++) diff |= block[hashOffset + i] ^ digest[i];
                return diff == 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void MzLicenseInit()
        {
            MzLanguageInit();
            if (String.IsNullOrEmpty(MzBrandName)) MzBrandName = "Team Zentrax";
            if (String.IsNullOrEmpty(MzBrandSubtitle)) MzBrandSubtitle = "Developed by Vineet";
            if (String.IsNullOrEmpty(MzSupportUrl)) MzSupportUrl = "https://t.me/zentraxios";

            MzRequest = null;
            MzLicenseValid = false;
            MzLicenseEverActive = false;
            MzExpiryUtc = DateTime.MinValue;
            MzFeatureMask = 0;
            MzFeatureMaskKnown = false;
            MzLastValidation = 0f;
            MzLeaseDeadline = 0f;
            MzNextRefresh = 0f;
            MzHeartbeatInterval = 5f;
            MzActiveNonce = "";
            MzLicenseState = "none";
            MzFailCount = 0;
            MzRetryAt = 0f;
            try
            {
                int lv;
                MzRemoteLayoutVersion = Int32.TryParse(PlayerPrefs.GetString("gs.LayoutVersion", "0"), out lv) ? lv : 0;
                string cachedLayout = PlayerPrefs.GetString("gs.LayoutJson", "");
                if (!String.IsNullOrEmpty(cachedLayout) && MzRemoteLayoutVersion > 0)
                {
                    MzApplyRemoteLayout(cachedLayout);
                }
            }
            catch (Exception) { MzUiCaughtErrors++; }

            try
            {
                string saved = PlayerPrefs.GetString(MzLicensePrefsKey, "");
                if (!String.IsNullOrEmpty(saved))
                {
                    MzLicenseKey = saved.Trim().ToUpperInvariant();
                    MzLicenseMessage = "Verifying saved license...";
                    MzLicenseState = "verifying";
                    MzBeginRead(false);
                }
                else
                {
                    MzLicenseKey = "";
                    MzLicenseMessage = "Enter your license key";
                    MzLicenseState = "none";
                    // First launch on iPhone: ask for clipboard access once and
                    // auto-paste a copied key (allowed by the user prompt).
                    if (MzClipboardPasteKey())
                    {
                        MzOpen = true;
                    }
                    else
                    {
                        MzOpen = true;
                    }
                }
            }
            catch (Exception)
            {
                MzLicenseKey = "";
                MzLicenseMessage = "Enter your license key";
                MzLicenseState = "none";
            }
        }

        public static string MzMaskedLicense()
        {
            if (String.IsNullOrEmpty(MzLicenseKey)) return "Not linked";
            int len = MzLicenseKey.Length;
            if (len <= 6) return "******";
            return MzLicenseKey.Substring(0, 4) + "••••" + MzLicenseKey.Substring(len - 4);
        }

        public static string MzJsonEscape(string value)
        {
            if (value == null) return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "");
        }

        public static bool MzMissing(JSONNode n)
        {
            return System.Object.ReferenceEquals(n, null) || n.IsNull || n.Tag == JSONNodeType.None;
        }

        public static void MzBeginRead() { MzBeginRead(false); }

        public static void MzBeginRead(bool isHeartbeat)
        {
            if (MzRequest != null) return;
            if (String.IsNullOrEmpty(MzLicenseKey))
            {
                MzLicenseState = "none";
                MzLicenseMessage = "Enter your license key";
                return;
            }
            string deviceId = MzDeviceId();
            string nonce = MzGenerateNonce();
            MzActiveNonce = nonce;
            string act = isHeartbeat ? "heartbeat" : "login";

            string json = "{\"action\":\"" + act + "\",\"key\":\"" + MzJsonEscape(MzLicenseKey) +
                          "\",\"device_id\":\"" + MzJsonEscape(deviceId) +
                          "\",\"nonce\":\"" + nonce + "\",\"protocol\":3,\"config_version\":" + MzRemoteLayoutVersion.ToString() + "}";
            try
            {
                byte[] body = Encoding.UTF8.GetBytes(json);
                var req = UnityWebRequest.Put(MzZtxAuthEndpoint, body);
                req.method = "POST";
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Cache-Control", "no-store");
                req.SetRequestHeader("Pragma", "no-cache");
                req.timeout = 10;
                MzRequest = req;
                MzRequestStage = isHeartbeat ? 2 : 1;
                MzRequestStarted = Time.realtimeSinceStartup;
                if (MzLicenseState != "active")
                {
                    MzLicenseState = "verifying";
                    if (!isHeartbeat) MzLicenseMessage = "Verifying license...";
                }
                req.SendWebRequest();
            }
            catch (Exception)
            {
                MzRequest = null;
                MzSoftFail("offline", "Connection error — retrying...", 3);
            }
        }

        // Legacy entry point: now a soft transient failure (keeps key + lease).
        public static void MzSilentFail(string message)
        {
            MzSoftFail(MzLicenseValid ? "error" : "offline", message, 3);
        }

        public static void MzReject(string message, bool clearSaved)
        {
            MzHardReject(clearSaved ? "invalid" : MzLicenseState, message, clearSaved);
        }

        public static void MzReject(string message) { MzReject(message, true); }

        public static void MzProcessSignedResponse(string rawJson)
        {
            string expectedNonce = MzActiveNonce;
            MzActiveNonce = "";
            if (String.IsNullOrEmpty(rawJson) || rawJson.Length > 65536 || String.IsNullOrEmpty(expectedNonce))
            {
                MzSoftFail("error", "Verification failed — retrying...", 3);
                return;
            }
            try
            {
                var root = JSONNode.Parse(rawJson);
                if (MzMissing(root) || !root.IsObject) { MzSoftFail("error", "Verification failed — retrying...", 3); return; }

                var payload = root["payload"];
                var sigNode = root["sig"];
                if (MzMissing(payload) || !payload.IsObject || MzMissing(sigNode) || !sigNode.IsString)
                {
                    MzSoftFail("error", "Verification failed — retrying...", 3);
                    return;
                }

                string status   = MzMissing(payload["status"]) ? "" : payload["status"].Value;
                string nonce    = MzMissing(payload["nonce"]) ? "" : payload["nonce"].Value;
                string devId    = MzMissing(payload["device_id"]) ? "" : payload["device_id"].Value;
                long expiresAt  = MzMissing(payload["expires_at"]) ? 0L : (long)payload["expires_at"].AsDouble;
                long serverTime = MzMissing(payload["server_time"]) ? 0L : (long)payload["server_time"].AsDouble;
                int hbSec       = MzMissing(payload["heartbeat_sec"]) ? 5 : (int)payload["heartbeat_sec"].AsDouble;
                int featMask    = MzMissing(payload["feature_mask"]) ? 0 : (int)payload["feature_mask"].AsDouble;
                string brand    = MzMissing(payload["brand"]) ? "Team Zentrax" : payload["brand"].Value;
                string subtitle = MzMissing(payload["subtitle"]) ? "Developed by Vineet" : payload["subtitle"].Value;
                string support  = MzMissing(payload["support_url"]) ? "https://t.me/zentraxios" : payload["support_url"].Value;

                if (!String.Equals(nonce, expectedNonce, StringComparison.Ordinal) ||
                    !String.Equals(devId, MzDeviceId(), StringComparison.Ordinal))
                {
                    MzSoftFail("error", "Authorization rejected — retrying...", 5);
                    return;
                }

                // v1 signature always covers the core fields.
                string canonicalV1 = status + "|" + nonce + "|" + devId + "|" + expiresAt + "|" +
                                     serverTime + "|" + hbSec + "|" + featMask + "|" +
                                     brand + "|" + subtitle + "|" + support;
                bool v1Ok = MzVerifyRsaSha256(canonicalV1, sigNode.Value);

                // v2 signature additionally covers kid/retry/detail/client_ui.
                // Extras are trusted only when the v2 signature verifies.
                bool extrasTrusted = false;
                int retryAfter = 0;
                string detail = "";
                string kid = "";
                var uiNode = payload["client_ui"];
                var sig2Node = root["sig2"];
                var kidNode = payload["kid"];
                if (!MzMissing(sig2Node) && sig2Node.IsString && !MzMissing(kidNode) && kidNode.IsString)
                {
                    kid = kidNode.Value;
                    retryAfter = MzMissing(payload["retry_after"]) ? 0 : (int)payload["retry_after"].AsDouble;
                    detail = MzMissing(payload["detail"]) ? "" : payload["detail"].Value;
                    if (String.Equals(kid, MzExpectedKid(), StringComparison.Ordinal))
                    {
                        string uiJson = MzClientUiCanonical(uiNode);
                        string canonicalV2 = "v2|" + kid + "|" + status + "|" + nonce + "|" + devId + "|" + expiresAt + "|" +
                                             serverTime + "|" + hbSec + "|" + featMask + "|" + retryAfter + "|" +
                                             brand + "|" + subtitle + "|" + support + "|" +
                                             MzHash(detail) + "|" + MzHash(uiJson);
                        extrasTrusted = MzVerifyRsaSha256(canonicalV2, sig2Node.Value);
                    }
                    else
                    {
                        // Key mismatch: v2 extras stay untrusted, but do not
                        // brick the build — fall through and let the v1
                        // signature below decide authorisation on its own.
                    }
                }

                // Protocol 3: signed server UI layout. Verified against the
                // same RSA key + kid; anything invalid keeps the cached or
                // built-in layout untouched.
                try
                {
                    var sig3Node = root["sig3"];
                    var layoutHashNode = payload["layout_hash"];
                    var layoutVerNode = payload["layout_version"];
                    if (!MzMissing(sig3Node) && sig3Node.IsString && !MzMissing(layoutHashNode) && layoutHashNode.IsString
                        && String.Equals(kid, MzExpectedKid(), StringComparison.Ordinal))
                    {
                        string lh = layoutHashNode.Value ?? "";
                        string canonicalV3 = "v3|" + kid + "|" + status + "|" + nonce + "|" + devId + "|" + expiresAt + "|" +
                                             serverTime + "|" + hbSec + "|" + featMask + "|" + lh;
                        if (MzVerifyRsaSha256(canonicalV3, sig3Node.Value))
                        {
                            var layoutNode = payload["layout"];
                            int lver = MzMissing(layoutVerNode) ? 0 : (int)layoutVerNode.AsDouble;
                            if (!MzMissing(layoutNode) && layoutNode.IsString)
                            {
                                string layoutStr = layoutNode.Value ?? "";
                                if (layoutStr.Length > 0 && String.Equals(MzHash(layoutStr), lh, StringComparison.Ordinal))
                                {
                                    MzApplyRemoteLayout(layoutStr);
                                    MzRemoteLayoutVersion = lver;
                                    try { PlayerPrefs.SetString("gs.LayoutVersion", lver.ToString()); PlayerPrefs.SetString("gs.LayoutJson", layoutStr); } catch (Exception) {}
                                }
                            }
                        }
                    }
                }
                catch (Exception) { MzUiCaughtErrors++; }

                if (!extrasTrusted && !v1Ok)
                {
                    MzSoftFail("error", "Authorization rejected — retrying...", 5);
                    return;
                }
                if (!v1Ok && !extrasTrusted) return;
                // When v2 verified, v1 may also be present and valid (same key);
                // when only v1 verified, unsigned extras stay untrusted.

                if (!String.IsNullOrEmpty(brand)) MzBrandName = brand;
                if (!String.IsNullOrEmpty(subtitle)) MzBrandSubtitle = subtitle;
                if (!String.IsNullOrEmpty(support)) MzSupportUrl = support;
                if (extrasTrusted && !String.IsNullOrEmpty(kid)) MzServerKid = kid;

                string serverMessage = MzMissing(root["message"]) ? "" : root["message"].Value;
                string displayDetail = extrasTrusted && !String.IsNullOrEmpty(detail) ? detail : "";

                if (!String.Equals(status, "ok", StringComparison.Ordinal))
                {
                    if (status == "maintenance")
                    {
                        MzSoftFail("maintenance", String.IsNullOrEmpty(serverMessage) ? "Server maintenance — retrying later..." : serverMessage, 15);
                        return;
                    }
                    if (status == "rate_limited")
                    {
                        MzSoftFail("rate_limited", String.IsNullOrEmpty(serverMessage) ? "Too many requests — retrying later..." : serverMessage, extrasTrusted && retryAfter > 0 ? retryAfter : 15);
                        return;
                    }
                    if (status == "paused")
                    {
                        MzHardReject("paused", String.IsNullOrEmpty(displayDetail) ? (String.IsNullOrEmpty(serverMessage) ? "License key is paused." : serverMessage) : serverMessage + " " + displayDetail, false);
                        return;
                    }
                    if (status == "device_limit")
                    {
                        MzHardReject("device_limit", String.IsNullOrEmpty(displayDetail) ? (String.IsNullOrEmpty(serverMessage) ? "Device limit reached for this key." : serverMessage) : serverMessage + " " + displayDetail, false);
                        return;
                    }
                    if (status == "device_mismatch")
                    {
                        MzHardReject("device_mismatch", String.IsNullOrEmpty(displayDetail) ? (String.IsNullOrEmpty(serverMessage) ? "Device not authorized for this key." : serverMessage) : serverMessage + " " + displayDetail, false);
                        return;
                    }
                    if (status == "invalid")
                    {
                        MzHardReject("invalid", String.IsNullOrEmpty(serverMessage) ? "Invalid license key." : serverMessage, true);
                        return;
                    }
                    if (status == "banned")
                    {
                        MzHardReject("banned", String.IsNullOrEmpty(serverMessage) ? "License key revoked." : serverMessage, true);
                        return;
                    }
                    if (status == "expired")
                    {
                        MzHardReject("expired", String.IsNullOrEmpty(serverMessage) ? "License key expired." : serverMessage, true);
                        return;
                    }
                    MzSoftFail("error", String.IsNullOrEmpty(serverMessage) ? "Verification error — retrying..." : serverMessage, 15);
                    return;
                }

                if (expiresAt <= serverTime)
                {
                    MzHardReject("expired", "License expired", true);
                    return;
                }

                MzHeartbeatInterval = Mathf.Clamp(hbSec, 2f, 60f);
                MzFeatureMask = featMask;
                MzFeatureMaskKnown = true;
                MzExpiryUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(expiresAt);

                float remaining = (float)(expiresAt - serverTime);
                float leaseWindow = Math.Min(remaining, MzHeartbeatInterval * 3f + 20f);
                if (leaseWindow < MzHeartbeatInterval + 5f) leaseWindow = Math.Min(remaining, MzHeartbeatInterval + 5f);
                MzLeaseDeadline = Time.realtimeSinceStartup + leaseWindow;
                MzLastValidation = Time.realtimeSinceStartup;
                MzNextRefresh = Time.realtimeSinceStartup + MzHeartbeatInterval;
                MzRetryAt = 0f;
                MzFailCount = 0;
                MzLicenseValid = true;
                MzLicenseEverActive = true;
                // Open once on first authorisation per launch so the user
                // always discovers the menu exists (gesture-only builds
                // have no floating icon to notice).
                if(!MzAutoOpenedOnce){MzAutoOpenedOnce=true;MzOpen=true;}
                MzLicenseState = "active";
                MzLicenseMessage = "Authorized";
                if (extrasTrusted) MzApplyClientUi(uiNode);
                try { PlayerPrefs.SetString(MzLicensePrefsKey, MzLicenseKey); } catch (Exception) {}
            }
            catch (Exception)
            {
                MzSoftFail("error", "Verification failed — retrying...", 3);
            }
        }

        public static void MzLicensePoll()
        {
            if (MzRequest != null)
            {
                if (MzRequest.isDone)
                {
                    string body = "";
                    long code = 0;
                    try { body = MzRequest.downloadHandler != null ? MzRequest.downloadHandler.text : ""; } catch (Exception) {}
                    try { code = MzRequest.responseCode; } catch (Exception) {}
                    try { MzRequest.Dispose(); } catch (Exception) {}
                    MzRequest = null;
                    string stageMsg = MzRequestStage == 2 ? "Connection lost — retrying..." : "Could not reach license server — retrying...";
                    // Only 2xx responses from the signed endpoint may
                    // authorise. An error status is mapped by code even if
                    // the body happens to contain a payload-shaped string.
                    if (code >= 400)
                    {
                        if (code == 429) MzSoftFail("rate_limited", "Too many requests — retrying later...", 20);
                        else if (code == 503) MzSoftFail("maintenance", "Server maintenance — retrying later...", 20);
                        else MzSoftFail("offline", stageMsg, 5);
                        return;
                    }
                    MzProcessSignedResponse(body);
                }
                else if (Time.realtimeSinceStartup - MzRequestStarted > 12f)
                {
                    try { MzRequest.Dispose(); } catch (Exception) {}
                    MzRequest = null;
                    MzSoftFail("offline", "Verification timeout — retrying...", 5);
                }
                return;
            }

            if (String.IsNullOrEmpty(MzLicenseKey)) return;
            float now = Time.realtimeSinceStartup;
            if (MzLicenseValid)
            {
                // Respect the backoff set by a failed heartbeat: without
                // this check every repaint retries immediately while the
                // lease is still alive and backoff never takes effect.
                if (MzRetryAt > 0f && now < MzRetryAt) return;
                if (MzNextRefresh > 0f && now >= MzNextRefresh) MzBeginRead(true);
                return;
            }
            // Retryable states re-authenticate with backoff; hard states
            // (invalid/banned/expired/paused/device_*) wait for the user.
            if (MzLicenseState == "verifying")
            {
                MzBeginRead(false);
                return;
            }
            if (MzLicenseState == "session_expired" || MzLicenseState == "offline" || MzLicenseState == "error"
                || MzLicenseState == "rate_limited" || MzLicenseState == "maintenance")
            {
                if (MzRetryAt > 0f && now >= MzRetryAt) MzBeginRead(MzLicenseEverActive);
            }
        }

        public static void MzLogout()
        {
            MzReject("Signed out", true);
            MzTab = MzTabIndexOfId("settings");
        }

        public static string MzExpiryDisplay()
        {
            if (!MzLicenseValid || MzExpiryUtc == DateTime.MinValue) return "Not active";
            if (MzExpiryUtc.Year >= 2090) return "Lifetime";
            TimeSpan rem = MzExpiryUtc - DateTime.UtcNow;
            if (rem.TotalSeconds <= 0) return "Expired";
            return ((int)rem.TotalDays) + "d " + rem.Hours + "h " + rem.Minutes + "m";
        }

        public static void MzOpenFeedback()
        {
            try
            {
                var method = typeof(Application).GetMethod("OpenURL", new Type[] { typeof(string) });
                if (method != null && !String.IsNullOrEmpty(MzSupportUrl))
                    method.Invoke(null, new object[] { MzSupportUrl });
            }
            catch (Exception) {}
        }

        public static void MzKeyPanel(float x, float y)
        {
            float o = MzOpenAnim;
            bool auth = MzAuthorized();
            const float w = 582f;

            MzSectionKicker(x, y, "LICENSE & DEVICE SESSION");
            float cy = y + 20f;
            MzCardShell(x, cy, w, 248f, false, 14f);

            // Hero Header + Status Pill
            MzTintCol(MzColText(o)); MzHeaderText(x + 16, cy + 14, 380, MzUiText("Persistent License Session"));
            MzTintCol(MzColMuted(o)); MzSubText(x + 16, cy + 38, 400, MzUiText(auth ? "Direct launch active until reset or revoked" : "Verify your license key to unlock menu"));

            Color pillCol = auth ? new Color(.063f, .725f, .506f, 1f) : new Color(.973f, .443f, .443f, 1f);
            MzTint(pillCol.r, pillCol.g, pillCol.b, .16f * o); MzFill(x + w - 104, cy + 16, 88, 26, 13);
            MzBorder(x + w - 104, cy + 16, 88, 26, 13, new Color(pillCol.r, pillCol.g, pillCol.b, .42f * o));
            MzTint(pillCol.r, pillCol.g, pillCol.b, o); MzFill(x + w - 94, cy + 26, 6, 6, 3);
            MzSmallCenter(x + w - 88, cy + 16, 66, 26, auth ? "ACTIVE" : "LOCKED");

            // Masked Key Box
            float ky = cy + 68f;
            MzTintCol(MzColSidebar(o)); MzFill(x + 16, ky, w - 32, 38, 9);
            MzBorder(x + 16, ky, w - 32, 38, 9, MzColBorder(o));
            MzTintCol(MzColMuted(o)); MzSmall(x + 28, ky + 9, 44, "KEY");
            MzTintCol(MzColText(o)); MzText(x + 70, ky + 7, w - 110, MzMaskedLicense());

            // 3-Column Meta Grid
            float my = ky + 48f;
            float mw = (w - 32 - 20) / 3f;
            string dev = MzDeviceId();
            if (dev != null && dev.Length > 14) dev = dev.Substring(0, 14) + "...";

            for (int i = 0; i < 3; i++)
            {
                float mx = x + 16 + i * (mw + 10);
                MzTintCol(MzColSidebar(o)); MzFill(mx, my, mw, 54, 9);
                MzBorder(mx, my, mw, 54, 9, MzColBorder(o));
                MzTintCol(MzColMuted(o));
                MzSmall(mx + 12, my + 7, mw - 24, i == 0 ? "STATUS" : i == 1 ? "REMAINING" : "DEVICE LOCK");
                if (i == 1 && auth) MzTint(.063f, .725f, .506f, o);
                else MzTintCol(MzColText(o));
                MzText(mx + 12, my + 26, mw - 24, i == 0 ? (MzLicenseMessage ?? "Ready") : i == 1 ? MzExpiryDisplay() : (dev ?? "Bound"));
            }

            // Action Buttons Row
            float by = my + 66f;
            float bw1 = auth ? 200f : 270f;
            MzAccent(o); MzFill(x + 16, by, bw1, 38, 9);
            MzTint(1, 1, 1, o); MzCenter(x + 16, by, bw1, 38, MzUiText(auth ? "Change Key" : "Enter License Key"));
            if (MzTap(x + 16, by, bw1, 38)) MzBeginCredentials();

            float sx = x + 16 + bw1 + 10;
            float bw2 = auth ? 186f : (w - 32 - bw1 - 10);
            MzTintCol(MzColCardHover(o)); MzFill(sx, by, bw2, 38, 9);
            MzBorder(sx, by, bw2, 38, 9, MzColBorderStrong(o));
            MzTintCol(MzColText(o)); MzCenter(sx, by, bw2, 38, MzUiText("Support / Telegram"));
            if (MzTap(sx, by, bw2, 38)) MzOpenFeedback();

            if (auth)
            {
                float lx = sx + bw2 + 10;
                float bw3 = x + w - 16 - lx;
                MzTint(.973f, .443f, .443f, .16f * o); MzFill(lx, by, bw3, 38, 9);
                MzBorder(lx, by, bw3, 38, 9, new Color(.973f, .443f, .443f, .38f * o));
                MzTint(.973f, .443f, .443f, o); MzCenter(lx, by, bw3, 38, MzUiText("Sign Out"));
                if (MzTap(lx, by, bw3, 38)) MzLogout();
            }
        }

        public static void MzLanguageSelectorRow(float x, float y, float o)
        {
            MzCardShell(x, y, 285, 44, false, 10);
            MzTintCol(MzColText(o)); MzText(x + 14, y + 10, 140, MzUiText("Language"));
            MzValueBadge(x + 285 - 110, y + 12, 96, MzLanguageNames[MzLanguage]);
            if (MzTap(x, y, 285, 44)) MzChooseLanguage = !MzChooseLanguage;
        }

        // Zero-clutter centered Auth Gate when unauthorized
        public static string MzLicenseStateTitle()
        {
            string st=MzLicenseState??"none";
            if(st=="maintenance")return "Server Maintenance";
            if(st=="invalid")return "Invalid Key";
            if(st=="device_limit")return "Device Limit Reached";
            if(st=="device_mismatch")return "Device Not Authorized";
            if(st=="banned")return "Key Revoked";
            if(st=="expired")return "Key Expired";
            if(st=="paused")return "Key Paused";
            if(st=="rate_limited")return "Too Many Requests";
            if(st=="verifying")return "Verifying Key";
            if(st=="active")return "Authorized";
            if(st=="offline"||st=="error"||st=="session_expired")return "Connection Issue";
            return "Enter Your Key";
        }

        public static Color MzLicenseStateColor()
        {
            string st=MzLicenseState??"none";
            if(st=="active")return new Color(.063f,.725f,.506f,1f);
            if(st=="verifying")return MzMenuAccent;
            if(st=="maintenance"||st=="rate_limited"||st=="offline"||st=="error"||st=="session_expired")return new Color(.95f,.62f,.18f,1f);
            if(st=="none")return MzMenuAccent;
            return new Color(.92f,.38f,.38f,1f);
        }

        // Flu-theme full-panel login: ONLY this page shows while unauthorized
        // (no menu chrome behind it). Clipboard-first auto-verify from the
        // clean state, manual typing as secondary path, every server state
        // (invalid/device-limit/maintenance/banned/expired/paused/offline)
        // gets its own titled, color-coded line.
        public static void MzLoginPopup()
        {
            float o=MzOpenAnim;
            float x=MzPanelX,y=MzPanelY;
            const float pw=800f,ph=500f;
            // Clipboard is probed only at launch (MzLicenseInit) and on the
            // explicit Paste & Verify button — not on a 1s loop, which
            // repeatedly triggered the iOS pasteboard prompt.
            MzTint(0,0,0,.45f*o);MzFill(x+4,y+7,pw,ph,18);
            MzTintCol(MzColSurface(.97f*o));MzFill(x,y,pw,ph,6);
            MzTintCol(MzColSidebar(.97f*o));MzFill(x,y,pw,22,6);
            MzTintCol(MzColSidebar(.97f*o));MzFill(x,y+16,pw,6,0);
            MzBorder(x,y,pw,ph,6,MzColBorderStrong(o));
            for(int d=0;d<3;d++){MzTintCol(MzColMuted(o));MzFill(x+pw*.5f-14+d*12,y+9,4,4,2);}
            // Close (single affordance; gesture reopens)
            MzTint(.973f,.443f,.443f,.16f*o);MzFill(x+pw-40,y+2,30,30,8);
            MzBorder(x+pw-40,y+2,30,30,8,new Color(.973f,.443f,.443f,.35f*o));
            MzTint(.973f,.443f,.443f,o);MzCenter(x+pw-40,y+1,30,30,"\u00d7");
            if(MzTap(x+pw-42,y,34,34)){MzOpen=false;MzDragMode=0;}
            const float gw=400f,gh=384f;
            float cx=x+(pw-gw)*.5f,cy=y+(ph-gh)*.5f+10f;
            MzCardShell(cx,cy,gw,gh,false,14f);
            Color pc=MzMenuAccent;
            MzTint(pc.r,pc.g,pc.b,.9f*o);MzFill(cx+40,cy,gw-80,3,1.5f);
            MzAccent(o);MzFill(cx+gw*.5f-32,cy+20,64,64,14);
            MzTint(1,1,1,o);MzCenter(cx+gw*.5f-32,cy+20,64,64,"Z");
            MzTintCol(MzColText(o));MzCenter(cx+20,cy+94,gw-40,26,MzBrandName);
            MzTintCol(MzColMuted(o));MzSmallCenter(cx+20,cy+120,gw-40,18,MzBrandSubtitle);
            Color sc=MzLicenseStateColor();
            MzTint(sc.r,sc.g,sc.b,.16f*o);MzFill(cx+gw*.5f-120,cy+146,240,26,13);
            MzBorder(cx+gw*.5f-120,cy+146,240,26,13,new Color(sc.r,sc.g,sc.b,.42f*o));
            MzTint(sc.r,sc.g,sc.b,o);MzFill(cx+gw*.5f-120+10,cy+156,7,7,3.5f);
            MzTint(sc.r,sc.g,sc.b,o);MzSmallCenter(cx+gw*.5f-84,cy+146,192,26,MzLicenseStateTitle());
            string msg=MzLicenseMessage??"Verify your license key to continue";
            if(MzRetryAt>Time.realtimeSinceStartup&&!MzLicenseValid)
            {
                int retryIn=(int)Math.Ceiling(MzRetryAt-Time.realtimeSinceStartup);
                msg+=" (retry in "+retryIn+"s)";
            }
            MzTintCol(MzColMuted(o));MzMessage(cx+24,cy+178,gw-48,36,MzUiText(msg));
            MzTintCol(MzColSidebar(o));MzFill(cx+34,cy+216,gw-68,44,8);
            MzBorder(cx+34,cy+216,gw-68,44,8,MzColBorderStrong(o));
            MzTintCol(MzColMuted(o));MzSmall(cx+48,cy+232,44,"KEY");
            if(String.IsNullOrEmpty(MzLicenseKey))
            {
                MzTintCol(MzColMuted(o));MzText(cx+92,cy+230,gw-140,MzUiText("ENTER YOUR KEY"));
            }
            else
            {
                MzTintCol(MzColText(o));MzText(cx+92,cy+230,gw-140,MzMaskedLicense());
            }
            bool busy=MzRequest!=null||MzLicenseState=="verifying";
            string busyTxt="Verifying";
            if(busy){int dots=(int)(Time.realtimeSinceStartup*2f)%4;for(int i=0;i<dots;i++)busyTxt+=".";}
            MzAccent(busy?.45f*o:o);MzFill(cx+34,cy+272,gw-68,44,8);
            MzTint(1,1,1,o);MzCenter(cx+34,cy+272,gw-68,44,busy?busyTxt:MzUiText("Paste & Verify Key"));
            if(!busy&&MzTap(cx+34,cy+272,gw-68,44))MzBeginCredentials();
            float sw2=gw-68;
            MzTintCol(MzColCardHover(o));MzFill(cx+34,cy+324,sw2*.62f,38,8);
            MzBorder(cx+34,cy+324,sw2*.62f,38,8,MzColBorder(o));
            MzTintCol(MzColText(o));MzCenter(cx+34,cy+324,sw2*.62f,38,MzUiText("Type Key Manually"));
            if(!busy&&MzTap(cx+34,cy+324,sw2*.62f,38))MzBeginManualCredentials();
            float supX=cx+44+sw2*.62f;
            MzTintCol(MzColCardHover(o));MzFill(supX,cy+324,sw2*.38f,38,8);
            MzBorder(supX,cy+324,sw2*.38f,38,8,MzColBorder(o));
            MzTintCol(MzColText(o));MzCenter(supX,cy+324,sw2*.38f,38,MzUiText("Support"));
            if(MzTap(supX,cy+324,sw2*.38f,38))MzOpenFeedback();
            MzTintCol(MzColMuted(o));MzSmall(cx+34,cy+368,200,MzUiText("Secure license session"));
            string hint=MzTriggerFingers().ToString()+"-finger tap x"+MzTriggerTaps().ToString();
            MzSmallCenter(cx+gw-164,cy+368,130,16,hint);
        }
    }
}
