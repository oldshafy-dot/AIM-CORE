using System;
using System.IO;
using UnityEngine;

namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static bool MzConfigCleanupAttempted, MzConfigRemoved, MzPatchRemoved, MzLegacyCleanupFinished;
        public static bool MzStealthCleanupDone, MzStealthCleanupGaveUp;
        public static int MzStealthCleanupTries;
        public static float MzStealthCleanupNext;

        public static bool MzRemoveOwnedArtifact(string path)
        {
            try{File.Delete(path);return true;}
            catch(DirectoryNotFoundException){return true;}
            catch(Exception){return false;}
        }

        // Deletes only this file when it exists, and reports whether the path is
        // really gone afterwards. Used by the bounded loader-artifact cleanup.
        public static bool MzRemoveIfPresent(string path)
        {
            try
            {
                if(!File.Exists(path))return true;
                if(!MzRemoveOwnedArtifact(path))return false;
                return !File.Exists(path);
            }
            catch(DirectoryNotFoundException){return true;}
            catch(Exception){return false;}
        }

        // Executed by the already loaded patch. It removes the external loader
        // files (both common case spellings) plus old WebView artifacts. It never
        // discovers or recursively deletes unrelated game data.
        public static void MzStealthCleanupPass()
        {
            try
            {
                string folder=Application.persistentDataPath;
                if(String.IsNullOrEmpty(folder))return;
                bool config=true;
                config=MzRemoveIfPresent(Path.Combine(folder,"localConfig.json"))&&config;
                config=MzRemoveIfPresent(Path.Combine(folder,"Localconfig.json"))&&config;
                config=MzRemoveIfPresent(Path.Combine(folder,"LocalConfig.json"))&&config;
                MzConfigRemoved=config;
                bool patch=true;
                patch=MzRemoveIfPresent(Path.Combine(folder,"Assembly-CSharp-patch.bytes"))&&patch;
                patch=MzRemoveIfPresent(Path.Combine(folder,"Assembly-CSharp-patch.bytes.bak"))&&patch;
                MzPatchRemoved=patch;
                if(!MzLegacyCleanupFinished)
                {
                    bool clean=true;
                    clean=MzRemoveIfPresent(Path.Combine(folder,"Zentrax-webview.log"))&&clean;
                    clean=MzRemoveIfPresent(Path.Combine(folder,"Zentrax-session.log"))&&clean;
                    clean=MzRemoveIfPresent(Path.Combine(folder,"Zentrax-startup.log"))&&clean;
                    clean=MzRemoveIfPresent(Path.Combine(folder,"Zentrax-error.log"))&&clean;
                    string legacy=Path.Combine(folder,"ZentraxWeb");
                    clean=MzRemoveIfPresent(Path.Combine(legacy,"menu.html"))&&clean;
                    // Nonrecursive delete preserves the folder if an unrelated
                    // file is inside it; that is intentional.
                    try{if(Directory.Exists(legacy))Directory.Delete(legacy,false);}
                    catch(DirectoryNotFoundException){}
                    catch(Exception){clean=false;}
                    MzLegacyCleanupFinished=clean;
                }
                MzStealthCleanupDone=MzConfigRemoved&&MzPatchRemoved;
            }
            catch(Exception) { /* Configuration I/O must never prevent the menu. */ }
        }

        public static void MzRemoveLocalConfig()
        {
            if(MzConfigCleanupAttempted)return;
            MzConfigCleanupAttempted=true;
            MzStealthCleanupPass();
        }

        // The first pass can race the IFix loader or a case-preserving file
        // handle. Retry a bounded number of times (only from the menu repaint,
        // never per player/frame) until both loader files are gone.
        public static void MzStealthCleanupTick()
        {
            if(MzStealthCleanupDone||MzStealthCleanupGaveUp)return;
            float now=Time.realtimeSinceStartup;
            if(MzStealthCleanupNext<=0f)MzStealthCleanupNext=now+.75f;
            if(now<MzStealthCleanupNext)return;
            MzStealthCleanupTries++;
            MzStealthCleanupPass();
            MzStealthCleanupNext=now+.5f;
            if(MzStealthCleanupDone)return;
            if(MzStealthCleanupTries>=20)MzStealthCleanupGaveUp=true;
        }

        public static string MzStealthCleanupLabel()
        {
            if(MzStealthCleanupDone)return "Loader files removed";
            if(MzStealthCleanupGaveUp)return "Cleanup blocked - restart after match";
            if(MzStealthCleanupTries>0)return "Cleaning loader files...";
            return "Cleanup scheduled at load";
        }
    }
}
