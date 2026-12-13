using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        // Legacy scroll scratch (replaced by the scroll system in ZentraxUi.cs;
        // fields kept because older saves/tests may reference them).
        public static float[] MzScroll,MzScrollTarget;
        public static float MzScrollDown,MzScrollStart;
        public static float MzHeadChance;
        public static float MzEspRange=300f;
        public static bool MzEnemyCounterEnabled=true;
        public static string MzChanceLabel;
        public static int MzChanceValue;
    }
}
