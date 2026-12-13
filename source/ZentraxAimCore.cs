using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        // ── Aim core v2: Visibility Check, sticky lock, automatic lead ──────
        // All tuning values are fixed constants chosen for reliable silent hits.
        // The ONLY new user control is the "Visibility Check" toggle.
        //   ON  (default): targets behind walls/obstacles are skipped.
        //   OFF: no skipping (wall lock allowed).
        // ESP line/skeleton colour always reflects true LOS (see MzEspVisible),
        // independent of this toggle.

        public static bool MzVisibilityCheck = true;
        public static bool MzVisInitDone;
        public static RaycastHit[] MzLosHits;

        // Sticky lock state (retained across frames while the target is valid).
        public static Player MzLockPlayer;
        public static Vector3 MzLockPoint;
        public static Vector3 MzLockVelocity;
        public static float MzLockSampleTime;
        public static float MzLockSince;
        public static float MzLockScore;

        // Top-candidate scratch (screen-distance ranked, no allocation per frame).
        public static Player[] MzCandPlayers;
        public static Vector3[] MzCandPoints;
        public static float[] MzCandScores;
        public static Vector2[] MzCandScreens;

        public const float MzLockMinHold = .35f;      // seconds before switching to a better target
        public const float MzBulletSpeed = 800f;      // m/s fallback, fixed lead model
        public const float MzLeadLag = .015f;         // seconds of extra latency allowance
        public const float MzLeadMaxOffset = .8f;     // metres, minimum cap so lead never overshoots

        // Per-kind bullet speeds (kind from MzAutoGun: 0 Rifle, 1 Sniper,
        // 2 HandGun, 4 ShotGun, 6 SMG, 8 CrossBow, 10 ExternalMachineGun,
        // 13 HeavyWeapon, 28 UGCSprayRifle). The old single 800 m/s model
        // systematically under-led fast/slow weapons at range. These are
        // starting estimates to be tuned against device tests.
        public static float MzBulletSpeedForKind()
        {
            int k = MzAutoKind;
            if (k == 1) return 1400f;
            if (k == 0) return 850f;
            if (k == 2) return 650f;
            if (k == 4) return 550f;
            if (k == 6) return 750f;
            if (k == 8) return 300f;
            if (k == 10) return 800f;
            if (k == 13) return 700f;
            if (k == 28) return 750f;
            return MzBulletSpeed;
        }

        public static float MzVecLen(Vector3 v){return Mathf.Sqrt(v.x*v.x+v.y*v.y+v.z*v.z);}
        public static Vector3 MzVecScale(Vector3 v,float s){return new Vector3(v.x*s,v.y*s,v.z*s);}
        public static Vector3 MzVecNorm(Vector3 v){float len=MzVecLen(v);return len>0?MzVecScale(v,1f/len):v;}

        public static void MzVisInit()
        {
            if (MzVisInitDone) return;
            MzVisInitDone = true;
            MzVisibilityCheck = true;
            try
            {
                string saved = PlayerPrefs.GetString("gs.VisibilityCheck", "1");
                MzVisibilityCheck = saved != "0";
            }
            catch (Exception) { MzVisibilityCheck = true; }
        }

        public static bool MzVisibilityOn()
        {
            MzVisInit();
            if(MzFeatureMaskKnown&&(MzFeatureMask&FEAT_VISIBILITY)==0)return true;
            return MzVisibilityCheck;
        }

        // Target priority: 0 = Near Crosshair, 1 = By Health (lowest HP).
        public static int MzTargetMode=-1;
        public static int MzGetTargetMode()
        {
            if(MzTargetMode>=0)return MzTargetMode;
            MzTargetMode=0;
            try{MzTargetMode=PlayerPrefs.GetString("gs.TargetMode.V1","0")=="1"?1:0;}catch(Exception){MzTargetMode=0;}
            return MzTargetMode;
        }
        public static void MzSetTargetMode(int mode)
        {
            MzTargetMode=mode==1?1:0;
            try{PlayerPrefs.SetString("gs.TargetMode.V1",MzTargetMode==1?"1":"0");}catch(Exception){}
            MzLockClear();
        }

        public static void MzSetVisibilityCheck(bool on)
        {
            MzVisInit();
            MzVisibilityCheck = on;
            try { PlayerPrefs.SetString("gs.VisibilityCheck", on ? "1" : "0"); } catch (Exception) {}
            MzLockPlayer = null; MzLockVelocity = new Vector3(); MzLockSampleTime = 0;
        }

        // True when something solid blocks the segment origin->point before the
        // target's own collider. Colliders belonging to the target never block;
        // hits within 1 m of the origin (own weapon/camera rig) are ignored.
        // Fail-closed: an unusable raycast reports blocked so Visibility Check
        // ON never locks through cover on a guess.
        public static bool MzLosBlocked(Vector3 origin, Vector3 point, Player target)
        {
            try
            {
                if (!MzPoint(origin) || !MzPoint(point)) return true;
                Vector3 delta = point - origin;
                float distance = MzVecLen(delta);
                if (!MzFinite(distance) || distance <= .001f) return true;
                if (MzLosHits == null) MzLosHits = new RaycastHit[32];
                else Array.Clear(MzLosHits, 0, MzLosHits.Length);
                Vector3 direction = MzVecScale(delta, 1f / distance);
                int count = Physics.RaycastNonAlloc(origin, direction, MzLosHits, distance, -5, QueryTriggerInteraction.Ignore);
                Transform targetRoot = target != null ? target.RootTransform : null;
                GameObject targetObject = target != null ? target.gameObject : null;
                Player localLos = null; Transform localRoot = null; GameObject localObject = null;
                try
                {
                    localLos = COW.GameFacade.GetLocalPlayerOrObServer();
                    if (localLos != null) { localRoot = localLos.RootTransform; localObject = localLos.gameObject; }
                }
                catch (Exception) {}
                if (count < 0) return true;
                if (count >= MzLosHits.Length)
                {
                    // Buffer full in dense scenes: fall back to the single
                    // nearest-hit raycast instead of guessing "blocked".
                    RaycastHit single;
                    if (!Physics.Raycast(origin, direction, out single, distance, -5, QueryTriggerInteraction.Ignore)) return false;
                    Collider sc = single.collider;
                    if (sc == null || !MzFinite(single.distance) || single.distance < 1f) return false;
                    Transform st = sc.transform;
                    if (st == null) return false;
                    if (localLos != null && (sc == localLos.HeadCollider || (localRoot != null && st.IsChildOf(localRoot)) || (localObject != null && st.IsChildOf(localObject.transform)))) return false;
                    if (target != null && (sc == target.HeadCollider || (targetRoot != null && st.IsChildOf(targetRoot)) || (targetObject != null && st.IsChildOf(targetObject.transform)))) return false;
                    return single.distance < distance - .05f;
                }
                float wall = distance + 1f, ownAt = distance + 1f;
                for (int i = 0; i < count; i++)
                {
                    Collider collider = MzLosHits[i].collider;
                    float at = MzLosHits[i].distance;
                    if (collider == null || !MzFinite(at) || at < 1f) continue;
                    Transform transform = collider.transform;
                    if (transform == null) continue;
                    if (localLos != null && (collider == localLos.HeadCollider || (localRoot != null && transform.IsChildOf(localRoot)) || (localObject != null && transform.IsChildOf(localObject.transform)))) continue;
                    bool own = target != null && (collider == target.HeadCollider
                        || (targetRoot != null && transform.IsChildOf(targetRoot))
                        || (targetObject != null && transform.IsChildOf(targetObject.transform)));
                    if (own) { if (at < ownAt) ownAt = at; }
                    else if (at < wall) wall = at;
                }
                // Visible when no wall intervenes, or the target's own surface
                // is reached before the nearest wall.
                return !(wall > distance - .05f || ownAt < wall);
            }
            catch (Exception) { return true; }
        }

        // Aim point for a player following the selected target part, computed
        // live every call (head = collider centre, neck = bone, body = torso).
        public static Vector3 MzLiveAimPoint(Player target)
        {
            Vector3 point = new Vector3();
            try
            {
                if (target == null) return point;
                if (MzTargetPart == 1)
                {
                    Transform neck = target.NeckBone;
                    if (neck != null) point = neck.position;
                }
                else if (MzTargetPart == 2)
                {
                    Transform root = target.RootTransform;
                    Transform head = target.GetHeadTF();
                    if (root != null && head != null) point = root.position + (head.position - root.position) * .57f;
                }
                else
                {
                    Collider headCollider = target.HeadCollider;
                    if (headCollider != null && MzPoint(headCollider.bounds.center)) point = MzHeadTopPoint(headCollider);
                    else
                    {
                        Transform head = target.GetHeadTF();
                        if (head != null) point = head.position;
                    }
                }
            }
            catch (Exception) { return new Vector3(); }
            return MzPoint(point) ? point : new Vector3();
        }

        public static void MzLockClear()
        {
            MzLockPlayer = null;
            MzLockPoint = new Vector3();
            MzLockVelocity = new Vector3();
            MzLockSampleTime = 0;
            MzLockSince = 0;
            MzLockScore = 0;
        }

        // Smooth velocity estimate of the locked aim point (for lead).
        public static void MzTrackPoint(Player target, Vector3 point)
        {
            try
            {
                float now = Time.realtimeSinceStartup;
                if (target != MzLockPlayer)
                {
                    MzLockPlayer = target;
                    MzLockPoint = point;
                    MzLockVelocity = new Vector3();
                    MzLockSampleTime = now;
                    MzLockSince = now;
                    return;
                }
                float dt = now - MzLockSampleTime;
                if (dt >= .004f && dt <= .12f && MzPoint(MzLockPoint))
                {
                    Vector3 inst = MzVecScale(point - MzLockPoint, 1f / dt);
                    if (MzPoint(inst))
                    {
                        float instLen = MzVecLen(inst);
                        // 28 m/s ceiling: sprint speeds fit under the old 12,
                        // vehicle speeds do not and were systematically
                        // under-led.
                        if (instLen > 28f) inst = MzVecScale(inst, 28f / instLen);
                        MzLockVelocity = MzLockVelocity * .7f + inst * .3f;
                    }
                }
                MzLockPoint = point;
                MzLockSampleTime = now;
            }
            catch (Exception) {}
        }

        public static Vector3 MzLeadPoint(Vector3 point, Vector3 origin)
        {
            try
            {
                if (!MzPoint(point) || !MzPoint(origin) || !MzPoint(MzLockVelocity)) return point;
                float distance = MzVecLen(point - origin);
                if (!MzFinite(distance)) return point;
                float flight = distance / MzBulletSpeedForKind() + MzLeadLag;
                Vector3 offset = MzLockVelocity * flight;
                float len = MzVecLen(offset);
                if (!MzFinite(len) || len <= 0) return point;
                // Cap grows with flight time (long-range targets legitimately
                // need metres of lead) but stays bounded against overshoot
                // when a target stops or turns.
                float cap = flight * 14f;
                if (cap < MzLeadMaxOffset) cap = MzLeadMaxOffset;
                if (cap > 2.2f) cap = 2.2f;
                if (len > cap) offset = offset * (cap / len);
                Vector3 led = point + offset;
                return MzPoint(led) ? led : point;
            }
            catch (Exception) { return point; }
        }

        // Clamp a lead-predicted point onto the target collider's surface so
        // the native hit registration always lands on the body, never in air
        // beside it. Falls back to the live point when no surface is found.
        public static Vector3 MzLedColliderPoint(Vector3 origin, Vector3 livePoint, Vector3 predictedPoint, Player target, Collider collider)
        {
            try
            {
                if (collider == null || !MzPoint(predictedPoint) || !MzPoint(origin)) return livePoint;
                Vector3 delta = predictedPoint - origin;
                float dist = MzVecLen(delta);
                if (!MzFinite(dist) || dist <= .001f) return livePoint;
                if (MzPoint(livePoint) && MzVecLen(predictedPoint - livePoint) < .02f) return livePoint;
                Vector3 direction = MzVecScale(delta, 1f / dist);
                if (MzLosHits == null) MzLosHits = new RaycastHit[32];
                else Array.Clear(MzLosHits, 0, MzLosHits.Length);
                int count = Physics.RaycastNonAlloc(origin, direction, MzLosHits, dist + 1f, -5, QueryTriggerInteraction.Ignore);
                Transform targetRoot = target != null ? target.RootTransform : null;
                GameObject targetObject = target != null ? target.gameObject : null;
                float best = dist + 1f;
                bool found = false;
                for (int i = 0; i < count; i++)
                {
                    Collider hit = MzLosHits[i].collider;
                    float at = MzLosHits[i].distance;
                    if (hit == null || !MzFinite(at) || at < 1f) continue;
                    Transform transform = hit.transform;
                    if (transform == null) continue;
                    // Only the intended collider counts. Accepting any of
                    // the target's colliders let a lead-predicted head ray
                    // clamp onto the chest/shoulder surface and silently
                    // register a body hit instead of a head hit.
                    bool own = hit == collider;
                    if (own && at < best) { best = at; found = true; }
                }
                if (!found) return livePoint;
                Vector3 surfacePoint = origin + direction * best;
                return MzPoint(surfacePoint) ? surfacePoint : livePoint;
            }
            catch (Exception) { return livePoint; }
        }

        public static void MzCandInit()
        {
            if (MzCandPlayers != null) return;
            MzCandPlayers = new Player[4];
            MzCandPoints = new Vector3[4];
            MzCandScores = new float[4];
            MzCandScreens = new Vector2[4];
        }

        // Insert into the top-4 screen-distance ranking (ascending score).
        public static void MzCandOffer(Player player, Vector3 point, Vector2 screen, float score)
        {
            MzCandInit();
            int pos = -1;
            for (int i = 0; i < 4; i++)
            {
                if (MzCandPlayers[i] == player) { pos = i; break; }
            }
            if (pos < 0)
            {
                pos = 4;
                for (int i = 0; i < 4; i++)
                {
                    if (MzCandPlayers[i] == null || score < MzCandScores[i]) { pos = i; break; }
                }
                if (pos >= 4) return;
                for (int i = 3; i > pos; i--)
                {
                    MzCandPlayers[i] = MzCandPlayers[i - 1];
                    MzCandPoints[i] = MzCandPoints[i - 1];
                    MzCandScores[i] = MzCandScores[i - 1];
                    MzCandScreens[i] = MzCandScreens[i - 1];
                }
            }
            MzCandPlayers[pos] = player;
            MzCandPoints[pos] = point;
            MzCandScreens[pos] = screen;
            MzCandScores[pos] = score;
        }

        // Server feature-mask gates. Until the first signed response arrives
        // (MzFeatureMaskKnown), features stay locally controllable; after
        // that the server bitmask is authoritative.
        public static bool MzAimbotAllowed()
        {
            return !MzFeatureMaskKnown || MzFeatureAllowed(FEAT_AIMBOT);
        }

        public static bool MzSilentAllowed()
        {
            return !MzFeatureMaskKnown || MzFeatureAllowed(FEAT_SILENT_AIM);
        }

        // Head aim point: upper part of the head collider. The raw bounds
        // centre sits low (the collider includes the neck), which turned
        // intended head shots into neck/body hits; aiming at the centre of
        // the top half keeps the point inside the head.
        public static Vector3 MzHeadTopPoint(Collider collider)
        {
            Vector3 c = collider.bounds.center;
            Vector3 e = collider.bounds.extents;
            if (!MzPoint(c) || !MzFinite(e.y) || e.y <= 0f) return c;
            return new Vector3(c.x, c.y + e.y * .5f, c.z);
        }

        // Head aim point: live head collider upper centre (falls back to the head bone).
        public static Vector3 MzHeadPoint(Player target)
        {
            try
            {
                if (target == null) return new Vector3();
                Collider collider = target.HeadCollider;
                if (collider != null && MzPoint(collider.bounds.center)) return MzHeadTopPoint(collider);
                Transform head = target.GetHeadTF();
                return head != null ? head.position : new Vector3();
            }
            catch (Exception) { return new Vector3(); }
        }

        // Menu-open gesture shape: exactly N fingers, exactly M taps.
        // Server defaults (when present) apply unless the user set local prefs.
        public static int MzTriggerFingers()
        {
            try
            {
                string local = PlayerPrefs.GetString("gs.TriggerFingers", "");
                int n;
                if (Int32.TryParse(local, out n) && n >= 2 && n <= 5) return n;
            }
            catch (Exception) {}
            return MzServerTriggerFingers >= 2 && MzServerTriggerFingers <= 5 ? MzServerTriggerFingers : 4;
        }

        public static int MzTriggerTaps()
        {
            try
            {
                string local = PlayerPrefs.GetString("gs.TriggerTaps", "");
                int n;
                if (Int32.TryParse(local, out n) && n >= 1 && n <= 5) return n;
            }
            catch (Exception) {}
            return MzServerTriggerTaps >= 1 && MzServerTriggerTaps <= 5 ? MzServerTriggerTaps : 3;
        }

        public static void MzCandClear()
        {
            MzCandInit();
            for (int i = 0; i < 4; i++) { MzCandPlayers[i] = null; MzCandScores[i] = float.MaxValue; }
        }
    }
}
