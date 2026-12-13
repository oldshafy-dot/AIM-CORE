using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static int MzControlId;
        public static int MzGestureKind;
        public static bool MzPointerCaptured,MzPressValid;
        public static float MzPressX,MzPressY;
        // Menu gesture: exactly N fingers (default 4), tapped M times (default 3).
        // Server/local trigger settings override the finger/tap counts.
        // Reflection avoids a compile-time dependency on InputLegacyModule.
        public static System.Reflection.MethodInfo MzTouchCountMethod,MzTouchGetMethod,MzTouchPhaseMethod;
        public static bool MzTouchApiChecked;
        public static void MzSetMenuMode(int mode)
        {
            // Gesture-only build: any legacy preference for the floating
            // badge is migrated to gesture and never honoured again.
            MzMenuMode=0;MzGestureTapCount=0;MzGestureHeld=false;
            try{PlayerPrefs.SetString("gs.MenuMode","0");}catch(Exception){}
        }
        public static void MzMenuGestureTick()
        {
            if(MzMenuMode!=0)return;
            try{
                if(!MzTouchApiChecked){
                    // Only latch once the reflection methods actually
                    // resolved; an early miss used to disable the gesture
                    // for the whole process lifetime with no retry.
                    Type input=Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule",false);
                    if(input==null)input=Type.GetType("UnityEngine.Input, UnityEngine.CoreModule",false);
                    Type touch=Type.GetType("UnityEngine.Touch, UnityEngine.InputLegacyModule",false);
                    if(touch==null)touch=Type.GetType("UnityEngine.Touch, UnityEngine.CoreModule",false);
                    if(input!=null){
                        MzTouchCountMethod=input.GetMethod("get_touchCount",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                        MzTouchGetMethod=input.GetMethod("GetTouch",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
                    }
                    if(touch!=null)MzTouchPhaseMethod=touch.GetMethod("get_phase",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance);
                    if(MzTouchCountMethod!=null&&MzTouchGetMethod!=null&&MzTouchPhaseMethod!=null)MzTouchApiChecked=true;
                }
                if(MzTouchCountMethod==null||MzTouchGetMethod==null||MzTouchPhaseMethod==null)return;
                int count=Convert.ToInt32(MzTouchCountMethod.Invoke(null,null));
                // Two ways to open: the server-configured gesture (default
                // 4 fingers x 3 taps) OR the universal 3-finger x 3 tap.
                // Either matching shape works, so the menu always has a
                // discoverable path even when the server shape differs
                // from what the user naturally tries first.
                int cfgFingers=MzTriggerFingers();
                bool isCfg=count==cfgFingers;
                bool isFallback=count==3;
                if(isCfg||isFallback){
                    int kind=isCfg?1:2;
                    int need=isCfg?MzTriggerTaps():3;
                    bool began=false;
                    for(int i=0;i<count;i++){
                        object touch=MzTouchGetMethod.Invoke(null,new object[]{i});
                        if(touch!=null&&Convert.ToInt32(MzTouchPhaseMethod.Invoke(touch,null))==0){began=true;break;}
                    }
                    if(!MzGestureHeld&&began){
                        float now=Time.realtimeSinceStartup;
                        if(now-MzGestureLast>.9f||MzGestureKind!=kind){MzGestureTapCount=0;MzGestureKind=kind;}
                        MzGestureHeld=true;MzGestureLast=now;MzGestureTapCount++;
                        if(MzGestureTapCount>=need){MzOpen=!MzOpen;MzGestureTapCount=0;MzGestureHeld=false;MzGestureKind=0;MzDragMode=0;}
                    }
                }else {MzGestureHeld=false;MzGestureKind=0;}
            }catch(Exception){MzGestureHeld=false;}
        }
        public static bool MzBeginPointer(EventType type)
        {
            if(type==EventType.Repaint)return true;
            // While open, the menu is a modal IMGUI surface: consume pointer
            // events even outside the panel so they do not reach underlying
            // IMGUI controls. Only presses inside the panel can trigger rows.
            bool modal=MzOpen;
            if(type==EventType.MouseDown){
                if(MzPointerCaptured)MzReleasePointer();
                bool panel=modal&&new Rect(MzPanelX,MzPanelY,800,500).Contains(MzPointer);
                // Do not make the whole screen modal. A press outside the menu
                // must continue to the game/other UI instead of freezing touch.
                // Gesture-only open: there is no floating badge anymore.
                if(!panel)return false;
                int owner=GUIUtility.hotControl;
                if(!modal&&owner!=0&&owner!=MzControlId)return false;
                GUIUtility.hotControl=MzControlId;
                MzPointerCaptured=true;MzPressValid=panel;
                MzPressX=MzPointer.x;MzPressY=MzPointer.y;MzDragged=false;
                return true;
            }
            if(!MzPointerCaptured){
                // Consume unmatched drags/releases while the modal UI is open,
                // without ever treating them as a new click on a menu control.
                if(!modal)return false;
                GUIUtility.hotControl=MzControlId;MzPointerCaptured=true;
                MzPressValid=false;MzDragged=false;
                return true;
            }
            if(GUIUtility.hotControl!=MzControlId){
                if(modal)GUIUtility.hotControl=MzControlId;
                else {MzPointerCaptured=false;MzPressValid=false;MzDragMode=0;return false;}
            }
            return true;
        }
        public static void MzReleasePointer()
        {
            try{if(MzPointerCaptured&&GUIUtility.hotControl==MzControlId)GUIUtility.hotControl=0;}catch(Exception){}
            MzPointerCaptured=false;MzPressValid=false;MzDragMode=0;MzDragged=false;
        }
        public static void MzFinishPointer(bool release,bool pointer)
        {
            // Only individual controls consume their own events. Do not consume the
            // entire pointer stream here; this was causing the right side of the
            // screen to feel frozen while the menu was open.
            if(release)MzReleasePointer();
        }
        // Floating badge removed: the menu opens by gesture only
        // (server-configured fingers x taps). MzBadgeImageInit decode in
        // ZentraxAssetIntegrity is now also unused but harmless.
    }
}
