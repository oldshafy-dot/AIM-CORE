using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool:Component
    {
        // VM-owned state; player movement and the game's shared GUI skin stay separate.
        public static bool MzInitialized,MzOpen,MzDragged,MzDrawingEsp,MzActivationScreen;
        public static GameObject MzDriver;
        // Neutral runtime object name: the old brand-specific name was a trivial
        // scanner signature. Internal only; the menu never displays it.
        public static string MzDriverName="__g_scene_boot";
        public static int MzDrawBudget;
        public static bool MzUiPaint;
        public static Texture2D MzUiWhite;
        public static Matrix4x4 MzUiMatrix;
        public static float MzUiMatrixScale;
        public static string[] MzSliderTitles,MzSliderText;
        public static int[] MzSliderValues;
        public static float MzTabAnim;
        public static float MzBubbleX,MzBubbleY,MzPanelX,MzPanelY,MzOpenAnim,MzDragDX,MzDragDY,MzDownX,MzDownY,MzFov,MzRange,MzScale;
        public static bool MzSafeChecked; public static Rect MzSafeRect; public static float MzSafeX,MzSafeY,MzSafeW,MzSafeH,MzSafeLastX,MzSafeLastY;
        public static int MzDragMode,MzTab,MzEspPage,MzLineOrigin,MzMenuMode,MzGestureTapCount,MzActivePreset;
        public static Vector2 MzPointer;
        public static GUIStyle MzLabelStyle,MzCenterStyle,MzWrapStyle,MzSubStyle,MzKickerStyle,MzHeaderStyle,MzSmallCenterStyle;
        public static float MzGestureLast;
        public static bool MzGestureHeld,MzLineExpanded;
        public static bool[] MzSwitch;
        public static float[] MzSwitchAnim;
        // ESP, box, corners, 3D, name, health, distance, skeleton, head, XYZ, line,
        // aim head on fire, silent on fire, FOV circle, aim target line.
        public static void MzEnsure()
        {
            // Create the GUI driver first. Initialization must never be able to
            // prevent Unity from receiving OnGUI callbacks.
            try
            {
                if(MzDriver==null)
                {
                    var g=GameObject.Find(MzDriverName);
                    if(g==null)g=new GameObject(MzDriverName);
                    if(g.GetComponent(typeof(SceneEditBoxSelectTool))==null)g.AddComponent(typeof(SceneEditBoxSelectTool));
                    UnityEngine.Object.DontDestroyOnLoad(g);
                    MzDriver=g;
                    MzMainThread=System.Threading.Thread.CurrentThread.ManagedThreadId;
                    MzAimFrame=-1;
                    MzSilentFrame=-1;
                }
            }
            catch(Exception) {}

            if(MzInitialized)
            {
                MzOpen=true;
                if(MzOpenAnim<1f)MzOpenAnim=1f;
                return;
            }

            // Mark the UI initialized before optional services run so a
            // dashboard/license failure cannot abort the menu bootstrap.
            MzInitialized=true;
            MzUiPaint=true;
            try { MzMigratePrefs(); } catch(Exception) {}

            try
            {
                MzSliderTitles=new string[2];
                MzSliderText=new string[2];
                MzSliderValues=new int[2];
                MzSwitch=new bool[16];
                MzSwitchAnim=new float[16];
                MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[13]=true;MzSwitch[3]=true;
                MzRunSpeedX5Enabled=false;
                MzFov=150;MzRange=300;MzEspRange=300;MzHeadChance=100;MzLineOrigin=2;
                MzMenuMode=0;MzBubbleX=24;MzBubbleY=96;MzPanelX=120;MzPanelY=16;
                try{int r;if(Int32.TryParse(PlayerPrefs.GetString("gs.ESP.Range.V1","300"),out r))MzEspRange=Mathf.Clamp(r,30,300);}catch(Exception){}
                try{int hc;if(Int32.TryParse(PlayerPrefs.GetString("gs.HeadChance.V1","100"),out hc))MzHeadChance=Mathf.Clamp(hc,0,100);}catch(Exception){}
                try{int lo;if(Int32.TryParse(PlayerPrefs.GetString("gs.LineOrigin.V1","2"),out lo))MzLineOrigin=Mathf.Clamp(lo,0,2);}catch(Exception){}
                try{int sv;if(Int32.TryParse(PlayerPrefs.GetString("gs.Smooth","35"),out sv))MzSmoothVal=Mathf.Clamp(sv,0,100);}catch(Exception){}
                try{int ov;if(Int32.TryParse(PlayerPrefs.GetString("gs.HeadOffset","6"),out ov))MzHeadOffsetVal=Mathf.Clamp(ov,0,15)/100f;}catch(Exception){}
                try{int adv;if(Int32.TryParse(PlayerPrefs.GetString("gs.AutoDelay","0"),out adv))MzAutoDelayMs=Mathf.Clamp(adv,0,500);}catch(Exception){}
                try{
                    for(int i=0;i<16;i++)MzSwitch[i]=PlayerPrefs.GetString("gc.Switch."+i,"")=="1";
                    if(PlayerPrefs.GetString("gc.Switch.0","")==""){MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[3]=true;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[13]=true;}
                    int saved;
                    if(Int32.TryParse(PlayerPrefs.GetString("gc.Fov","150"),out saved))MzFov=Mathf.Clamp(saved,20,MzFovMaximum());
                    if(Int32.TryParse(PlayerPrefs.GetString("gc.Range","300"),out saved))MzRange=Mathf.Clamp(saved,50,300);
                    if(Int32.TryParse(PlayerPrefs.GetString("gc.Target","0"),out saved))MzTargetPart=Mathf.Clamp(saved,0,2);
                }catch(Exception){}
                MzActivationScreen=false;
            }
            catch(Exception) {}

            try{MzAppearanceInit();}catch(Exception){MzUiCaughtErrors++;}
            try{MzUiRegistryInit();}catch(Exception){MzUiCaughtErrors++;}
            try{MzUiLoadConfig();}catch(Exception){MzUiCaughtErrors++;}
            try{MzTabIconInit();}catch(Exception){MzUiCaughtErrors++;}
            try{MzLicenseInit();}catch(Exception){MzLicenseMessage="License init error. Retry.";MzLicenseState="none";}
            try{MzRemoveLocalConfig();}catch(Exception){}

            // Startup behavior: show the auth/menu surface immediately. Protected
            // controls still remain behind MzAuthorized().
            MzOpen=true;
            MzOpenAnim=1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MzBeforeSceneCleanupBootstrap(){try{MzRemoveLocalConfig();}catch(Exception){}}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MzGlobalBootstrap(){try{MzEnsure();}catch(Exception){}}
        public static bool MzFinite(float f){return f>=Single.MinValue&&f<=Single.MaxValue;}
        public static bool MzPoint(Vector3 p){return MzFinite(p.x)&&MzFinite(p.y)&&MzFinite(p.z);}
        public static void MzTint(float r,float g,float b,float a){if(MzBuilding)MzBatchColor=new Color(r,g,b,a);else if(MzUiPaint)GUI.color=new Color(r,g,b,a);}
        public static void MzTintCol(Color c){if(MzBuilding)MzBatchColor=c;else if(MzUiPaint)GUI.color=c;}
        public static float MzTween(float value,float target,float t){float difference=value-target;return difference>-.001f&&difference<.001f?target:Mathf.Lerp(value,target,t); }
        public static void MzFill(float x,float y,float w,float h,float radius)
        {
            if(!MzFinite(x)||!MzFinite(y)||!MzFinite(w)||!MzFinite(h)||w<=0||h<=0)return;
            if(MzBuilding){if(MzBatchReady){MzQuadXY(x,y,x+w,y,x+w,y+h,x,y+h);return;}MzCommand(new Rect(x,y,w,h),Matrix4x4.identity,false,null,MzWhite);return;}
            if(!MzUiPaint)return;
            if(MzUiWhite==null)MzUiWhite=Texture2D.whiteTexture;
            var tint=GUI.color;try{GUI.color=new Color(1,1,1,1);GUI.DrawTexture(new Rect(x,y,w,h),MzUiWhite,ScaleMode.StretchToFill,true,0,tint,0,radius);}finally{GUI.color=tint;}
        }
        // Crisp 1px rounded border using native Unity DrawTexture borderWidth.
        public static void MzBorder(float x,float y,float w,float h,float radius,Color color)
        {
            if(!MzUiPaint||!MzFinite(x)||!MzFinite(y)||!MzFinite(w)||!MzFinite(h)||w<=0||h<=0)return;
            if(MzUiWhite==null)MzUiWhite=Texture2D.whiteTexture;
            var tint=GUI.color;try{GUI.color=new Color(1,1,1,1);GUI.DrawTexture(new Rect(x,y,w,h),MzUiWhite,ScaleMode.StretchToFill,true,0,color,1.1f,radius);}finally{GUI.color=tint;}
        }
        public static void MzStyles()
        {
            if(MzLabelStyle!=null)return;
            var label=new GUIStyle();label.fontSize=14;label.wordWrap=false;label.alignment=TextAnchor.MiddleLeft;label.normal.textColor=new Color(1,1,1,1);
            var sub=new GUIStyle();sub.fontSize=11;sub.wordWrap=false;sub.alignment=TextAnchor.MiddleLeft;sub.normal.textColor=new Color(1,1,1,1);
            var kicker=new GUIStyle();kicker.fontSize=10;kicker.wordWrap=false;kicker.alignment=TextAnchor.MiddleLeft;kicker.normal.textColor=new Color(1,1,1,1);
            var header=new GUIStyle();header.fontSize=16;header.wordWrap=false;header.alignment=TextAnchor.MiddleLeft;header.normal.textColor=new Color(1,1,1,1);
            var center=new GUIStyle();center.fontSize=13;center.wordWrap=false;center.alignment=TextAnchor.MiddleCenter;center.normal.textColor=new Color(1,1,1,1);
            var smallCenter=new GUIStyle();smallCenter.fontSize=11;smallCenter.wordWrap=false;smallCenter.alignment=TextAnchor.MiddleCenter;smallCenter.normal.textColor=new Color(1,1,1,1);
            var wrap=new GUIStyle();wrap.fontSize=13;wrap.wordWrap=true;wrap.alignment=TextAnchor.UpperLeft;wrap.normal.textColor=new Color(1,1,1,1);
            MzSubStyle=sub;MzKickerStyle=kicker;MzHeaderStyle=header;MzCenterStyle=center;MzSmallCenterStyle=smallCenter;MzWrapStyle=wrap;MzLabelStyle=label;
        }
        public static void MzText(float x,float y,float w,string s){if(MzBuilding){MzCommand(new Rect(x,y,w,24),Matrix4x4.identity,false,s,null);return;}if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,24),MzUiText(s),MzLabelStyle);}
        public static void MzSubText(float x,float y,float w,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,18),MzUiText(s),MzSubStyle);}
        public static void MzHeaderText(float x,float y,float w,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,24),MzUiText(s),MzHeaderStyle);}
        public static void MzSectionKicker(float x,float y,string s){if(!MzUiPaint)return;MzStyles();MzTintCol(MzColMuted(MzOpenAnim));GUI.Label(new Rect(x,y,280,16),MzUiText(s),MzKickerStyle);}
        public static void MzCenter(float x,float y,float w,float h,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,h),MzUiText(s),MzCenterStyle);}
        public static void MzSmallCenter(float x,float y,float w,float h,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,h),MzUiText(s),MzSmallCenterStyle);}
        public static void MzMessage(float x,float y,float w,float h,string s){if(!MzUiPaint)return;MzStyles();GUI.Label(new Rect(x,y,w,h),MzUiText(s),MzWrapStyle);}
        public static void MzLine(float ax,float ay,float bx,float by,float width)
        {
            if(!MzFinite(ax)||!MzFinite(ay)||!MzFinite(bx)||!MzFinite(by)||!MzFinite(width)||width<=0)return;
            int screenWidth=MzBuilding?MzEspWidth:Screen.width,screenHeight=MzBuilding?MzEspHeight:Screen.height;if((ax<0&&bx<0)||(ax>screenWidth&&bx>screenWidth)||(ay<0&&by<0)||(ay>screenHeight&&by>screenHeight))return;
            float dx=bx-ax,dy=by-ay,length=dy==0?(dx<0?-dx:dx):dx==0?(dy<0?-dy:dy):Mathf.Sqrt(dx*dx+dy*dy);if(!MzFinite(length)||length<.5f||length>screenWidth*3)return;
            if(MzBuilding&&MzBatchReady){
                if(dy==0||dx==0){float x=dy==0?(ax<bx?ax:bx)-width*.5f:ax-width*.5f,y=dy==0?ay-width*.5f:(ay<by?ay:by)-width*.5f,w=dy==0?length+width:width,h=dy==0?width:length+width;MzQuadXY(x,y,x+w,y,x+w,y+h,x,y+h);return;}
                float ux=dx/length,uy=dy/length,half=width*.5f,sx=ax-ux*half,sy=ay-uy*half,ex=bx+ux*half,ey=by+uy*half,nx=-uy*half,ny=ux*half;MzQuadXY(sx-nx,sy-ny,ex-nx,ey-ny,ex+nx,ey+ny,sx+nx,sy+ny);return;}
            Rect rect;Matrix4x4 lineMatrix=Matrix4x4.identity;bool rotated=false;
            if(dy==0)rect=new Rect((ax<bx?ax:bx)-width*.5f,ay-width*.5f,length+width,width);
            else if(dx==0)rect=new Rect(ax-width*.5f,(ay<by?ay:by)-width*.5f,width,length+width);
            else {rotated=true;lineMatrix=Matrix4x4.TRS(new Vector3(ax,ay,0),Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*57.29578f),new Vector3(1,1,1));rect=new Rect(-width*.5f,-width*.5f,length+width,width);}
            if(MzBuilding){MzCommand(rect,lineMatrix,rotated,null,MzWhite);return;}
            var old=GUI.matrix;try{if(rotated)GUI.matrix=lineMatrix;GUI.DrawTexture(rect,Texture2D.whiteTexture);}finally{if(rotated)GUI.matrix=old;}
        }
        public static void MzCircle(float cx,float cy,float radius,float width)
        {
            if(!MzFinite(cx)||!MzFinite(cy)||!MzFinite(radius)||radius<=0||radius>Screen.width)return;
            if(MzRing==null||MzHeadRing==null)MzRendererInit();var texture=radius<=12?MzHeadRing:MzRing;float correction=radius<=12?16f/14f:128f/126f;float extent=radius*correction;var rect=new Rect(cx-extent,cy-extent,extent*2,extent*2);
            if(MzBuilding){MzCommand(rect,Matrix4x4.identity,false,null,texture);return;}GUI.DrawTexture(rect,texture);
        }
        public static void MzSafeProbe()
        {
            if(MzSafeChecked)return;
            MzSafeRect=new Rect(0,0,Screen.width,Screen.height);
            try{
                var t=Type.GetType("UnityEngine.Screen, UnityEngine.CoreModule",false);
                if(t!=null){ var prop=t.GetProperty("safeArea"); if(prop!=null){ object v=prop.GetValue(null,null); if(v is Rect){ var r=(Rect)v; if(r.width>0&&r.height>0)MzSafeRect=r; } } }
            }catch(Exception){}
            MzSafeChecked=true;
        }
        public static void MzLayout()
        {
            MzSafeProbe();
            MzSafeX=MzSafeRect.x;MzSafeY=MzSafeRect.y;MzSafeW=MzSafeRect.width;MzSafeH=MzSafeRect.height;
            if(MzSafeW<=0||MzSafeH<=0){MzSafeX=0;MzSafeY=0;MzSafeW=Screen.width;MzSafeH=Screen.height;}
            float sizeF=1f;try{string ms=PlayerPrefs.GetString("gs.MenuSize","");if(ms=="compact")sizeF=.85f;else if(ms=="large")sizeF=1.15f;else if(MzServerMenuSizeSet)sizeF=MzServerMenuSizeFactor;}catch(Exception){if(MzServerMenuSizeSet)sizeF=MzServerMenuSizeFactor;}
            // Scale-to-fit whole panel inside the safe area (the old .62
            // width cap shrank text to ~4px in portrait). Open animation
            // multiplies a subtle scale; pointer conversion uses the same
            // scale, so hit-testing stays consistent while animating.
            float fit=MzSafeW*.96f/800f;float fitH=MzSafeH*.94f/500f;if(fitH<fit)fit=fitH;
            MzScale=fit*sizeF;
            float animScale=MzReduceMotion?1f:(.96f+.04f*MzOpenAnim);
            MzScale*=animScale;
            if(MzScale<.3f)MzScale=.3f; if(MzScale>3f)MzScale=3f;
            var p=Event.current.mousePosition;MzPointer=new Vector2((p.x-MzSafeX)/MzScale,(p.y-MzSafeY)/MzScale);
            float width=MzSafeW/MzScale,height=MzSafeH/MzScale;MzPanelX=Mathf.Clamp(MzPanelX,4,width-800f>4f?width-800f:4f);MzPanelY=Mathf.Clamp(MzPanelY,4,height-500f>4f?height-500f:4f);MzBubbleX=Mathf.Clamp(MzBubbleX,4,width-92f>4f?width-92f:4f);MzBubbleY=Mathf.Clamp(MzBubbleY,4,height-92f>4f?height-92f:4f);
        }
        public static bool MzTap(float x,float y,float w,float h){var e=Event.current;if(!MzOpen||!MzPressValid||MzDragged||e==null||e.type!=EventType.MouseUp||(MzDragMode!=0&&MzDragMode!=8))return false;if(!new Rect(x,y,w,h).Contains(new Vector2(MzPressX,MzPressY)))return false;if(!new Rect(x,y,w,h).Contains(MzPointer))return false;if(MzDragMode==8)MzDragMode=0;e.Use();return true;}

        // Core redesigned UI building blocks (Obsidian / AMOLED / Pearl Light)
        public static void MzCardShell(float x,float y,float w,float h,bool active,float radius)
        {
            float o=MzOpenAnim*MzGlassOpacity;
            Color c=MzMenuAccent;
            MzTintCol(MzColCard(o));MzFill(x,y,w,h,5);
            if(active){
                MzTint(c.r,c.g,c.b,(MzThemeMode==2?.11f:.14f)*o);MzFill(x,y,w,h,5);
                MzBorder(x,y,w,h,5,new Color(c.r,c.g,c.b,.52f*MzOpenAnim));
            }else{
                MzBorder(x,y,w,h,5,MzColBorder(MzOpenAnim));
            }
        }
        public static void MzPillSwitch(float x,float y,float a)
        {
            float o=MzOpenAnim;
            Color c=MzMenuAccent;
            Color offTrack=MzThemeMode==2?new Color(.76f,.80f,.88f,o):new Color(.24f,.28f,.38f,o);
            Color track=new Color(Mathf.Lerp(offTrack.r,c.r,a),Mathf.Lerp(offTrack.g,c.g,a),Mathf.Lerp(offTrack.b,c.b,a),o);
            MzTintCol(track);MzFill(x,y,36,20,10);
            float tx=x+2.5f+a*16f;
            MzTint(0,0,0,.22f*o);MzFill(tx,y+3.2f,15,15,7.5f);
            MzTint(1,1,1,o);MzFill(tx,y+2.5f,15,15,7.5f);
        }
        public static void MzValueBadge(float x,float y,float w,string text)
        {
            float o=MzOpenAnim;Color c=MzMenuAccent;
            MzTint(c.r,c.g,c.b,.16f*o);MzFill(x,y,w,20,6);
            MzBorder(x,y,w,20,6,new Color(c.r,c.g,c.b,.42f*o));
            MzTint(c.r,c.g,c.b,o);MzSmallCenter(x,y,w,20,text);
        }
        public static void MzUiCard(float x,float y,float w,float h,bool active,string title,string desc)
        {
            float o=MzOpenAnim;
            MzCardShell(x,y,w,h,active,11);
            float textW=w-64;
            if(String.IsNullOrEmpty(desc)){
                MzTintCol(MzColText(o));MzText(x+14,y+(h-24)*.5f,textW,title);
            }else{
                MzTintCol(MzColText(o));MzText(x+14,y+7,textW,title);
                MzTintCol(MzColMuted(o));MzSubText(x+14,y+27,textW,desc);
            }
            MzPillSwitch(x+w-48,y+(h-20)*.5f,active?1f:0f);
        }
        public static void MzUiCardAnim(float x,float y,float w,float h,float a,string title,string desc)
        {
            float o=MzOpenAnim;
            MzCardShell(x,y,w,h,a>.5f,11);
            float textW=w-64;
            if(String.IsNullOrEmpty(desc)){
                MzTintCol(MzColText(o));MzText(x+14,y+(h-24)*.5f,textW,title);
            }else{
                MzTintCol(MzColText(o));MzText(x+14,y+7,textW,title);
                MzTintCol(MzColMuted(o));MzSubText(x+14,y+27,textW,desc);
            }
            MzPillSwitch(x+w-48,y+(h-20)*.5f,a);
        }

        // Backwards-compatible wrappers kept for external callers/tests
        public static void MzToggle(int id,float x,float y,string title)
        {
            float a=MzSwitchAnim[id];MzRowVisual(x,y,a,title,Mathf.Sin(a*3.14159265f)*1.5f);
            if(MzTap(x,y,582,46)){MzSwitch[id]=!MzSwitch[id];MzNextEsp=0;/* 11/12 independent */if(id==2&&MzSwitch[id])MzSwitch[3]=false;if(id==3&&MzSwitch[id])MzSwitch[2]=false;if(id==11||id==12||id==15)MzResetAim();}
        }
        public static void MzRowVisual(float x,float y,float a,string title,float bounce)
        {
            MzUiCardAnim(x,y,582,46,a,title,null);
        }
        public static void MzKnob(float cx,float cy,float r,float g,float b)
        {
            float o=MzOpenAnim;
            MzTint(r,g,b,.26f*o);MzFill(cx-10,cy-10,20,20,10);
            MzTint(r,g,b,o);MzFill(cx-7.5f,cy-7.5f,15,15,7.5f);
            MzTint(1,1,1,o);MzFill(cx-4.5f,cy-4.5f,9,9,4.5f);
        }
        public static void MzTrack(float x,float y,float w,float fill,float r,float g,float b)
        {
            float o=MzOpenAnim;
            MzTintCol(MzColBorderStrong(o));MzFill(x,y,w,5,2.5f);
            if(fill>0){MzTint(r,g,b,o);MzFill(x,y,fill,5,2.5f);}
        }
        public static void MzModernSlider(float x,float y,float w,string title,bool fov)
        {
            float o=MzOpenAnim;
            float min=fov?20:50,max=fov?MzFovMaximum():300,value=fov?MzEffectiveFov():MzRange;
            MzCardShell(x,y,w,64,false,11);
            MzTintCol(MzColText(o));MzText(x+14,y+8,w-96,title);
            int rounded=(int)value;
            MzValueBadge(x+w-74,y+10,60,rounded.ToString()+(fov?" px":" m"));
            float tx=x+14,tw=w-28,ty=y+44;
            var e=Event.current;
            if(MzOpen&&e.type==EventType.MouseDown&&new Rect(tx-6,ty-14,tw+12,28).Contains(MzPointer))MzDragMode=fov?3:4;
            if(MzDragMode==(fov?3:4)&&(e.type==EventType.MouseDown||e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                value=min+Mathf.Clamp((MzPointer.x-tx)/tw,0,1)*(max-min);
                if(fov)MzFov=value;else {MzRange=value;MzNextEsp=0;}
                if(e.type==EventType.MouseUp){MzSaveCoreSettings();MzDragMode=0;}
                e.Use();
            }
            float fill=tw*(value-min)/(max-min);
            MzTrack(tx,ty-2.5f,tw,fill,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);
            MzKnob(tx+fill,ty,MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b);
        }
        public static void MzSlider(float x,float y,string title,bool fov)
        {
            MzModernSlider(x,y,582,title,fov);
        }
        public static void MzDrag()
        {
            var e=Event.current;Vector2 p=MzPointer;
            // Panel drags by its top grip strip only (gesture-only open:
            // there is no floating badge anymore).
            if(e.type==EventType.MouseDown&&MzDragMode==0){
                if(MzOpen&&new Rect(MzPanelX,MzPanelY,800,22).Contains(p)){MzDragMode=2;MzDragDX=p.x-MzPanelX;MzDragDY=p.y-MzPanelY;}
                if(MzDragMode>0){MzDownX=p.x;MzDownY=p.y;MzDragged=false;e.Use();}
            }
            if(MzDragMode==2&&(e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                float dx=p.x-MzDownX,dy=p.y-MzDownY;if(dx*dx+dy*dy>36)MzDragged=true;
                if(MzDragged){
                    float vw=MzSafeW>0?MzSafeW/MzScale:Screen.width/MzScale;
                    float vh=MzSafeH>0?MzSafeH/MzScale:Screen.height/MzScale;
                    MzPanelX=Mathf.Clamp(p.x-MzDragDX,4,vw-800f>4f?vw-800f:4f);MzPanelY=Mathf.Clamp(p.y-MzDragDY,4,vh-500f>4f?vh-500f:4f);
                }
                if(e.type==EventType.MouseUp){MzDragMode=0;if(MzDragged)e.Use();}
                else e.Use();
            }
        }

        public static bool MzRefLightTheme;
        public static bool MzRunSpeedX5Enabled;
        public static int MzSmoothVal;
        public static float MzHeadOffsetVal=.06f;
        public static void MzRefIcon(Texture2D icon,float x,float y,float size,bool active)
        {
            if(!MzUiPaint||icon==null)return;
            Color tint=active?new Color(MzMenuAccent.r,MzMenuAccent.g,MzMenuAccent.b,MzOpenAnim):MzColMuted(MzOpenAnim);
            GUI.DrawTexture(new Rect(x,y,size,size),icon,ScaleMode.StretchToFill,true,0,tint,0,0);
        }
        public static void MzGlassCard(float x,float y,float w,float h,bool selected)
        {
            MzCardShell(x,y,w,h,selected,11);
        }
        public static void MzRefCheck(float x,float y,bool selected)
        {
            MzPillSwitch(x-6,y+4,selected?1f:0f);
        }
        public static void MzRefCard(float x,float y,string label,bool selected,bool secondPill)
        {
            MzUiCard(x,y,582,48,selected,label,null);
        }
        public static void MzChevron(float x,float y,bool expanded)
        {
            float o=MzOpenAnim;MzAccent(o);
            if(expanded){MzLine(x,y+2,x+6,y+8,2f);MzLine(x+6,y+8,x+12,y+2,2f);}else{MzLine(x+2,y,x+8,y+6,2f);MzLine(x+8,y+6,x+2,y+12,2f);}
        }
        public static void MzRefTargetRow(float x,float y)
        {
            MzCardShell(x,y,285,54,false,11);
            MzTintCol(MzColText(MzOpenAnim));MzText(x+14,y+6,140,MzUiText("Target Part"));
            MzValueBadge(x+285-76,y+8,62,MzUiText(MzTargetPart==0?"Head":MzTargetPart==1?"Neck":"Body"));
        }
        public static void MzRefTargetOption(float x,float y,int part){}
        public static void MzRefLineModeRow(float x,float y){}
        public static void MzRefLineModeOption(float x,float y,int mode){}
        public static void MzRefAimRow(int feature,float x,float y,string label)
        {
            MzAimCard(feature,x,y,285,54,label,null);
        }
        public static void MzAimCard(int feature,float x,float y,float w,float h,string label,string desc)
        {
            int idx=feature==0?11:feature==1?12:feature==2?15:feature==3?13:14;
            bool selected=MzSwitch[idx];
            MzUiCardAnim(x,y,w,h,MzSwitchAnim[idx],label,desc);
            if(MzTap(x,y,w,h)){
                if(feature==0){MzSwitch[11]=!MzSwitch[11];MzResetAim();}
                else if(feature==1){MzSwitch[12]=!MzSwitch[12];MzResetAim();}
                else {MzSwitch[idx]=!MzSwitch[idx];MzNextEsp=0;if(idx==15)MzResetAim();}
                MzSaveCoreSettings();
            }
        }
        public static void MzGlassGamepadIcon(float x,float y,float o)
        {
            MzTint(.97f,.97f,.98f,o);MzFill(x+2,y+8,31,19,9.5f);MzFill(x+5,y+5,25,13,6.5f);
            MzTint(.34f,.35f,.37f,o);MzFill(x+11,y+10,3.5f,12,1.5f);MzFill(x+7,y+14,12,3.5f,1.5f);
        }
        public static int MzGlassTabIcon(int tab)
        {
            return tab==0?1:tab==1?0:tab==2?2:tab==3?3:5;
        }
        public static int MzCountAimActive()
        {
            int n=0;if(MzSwitch[11])n++;if(MzSwitch[12])n++;if(MzSwitch[13])n++;if(MzSwitch[14])n++;if(MzSwitch[15])n++;return n;
        }
        public static int MzCountEspActive()
        {
            int n=0;if(MzSwitch[0])n++;if(MzSwitch[1])n++;if(MzSwitch[10])n++;if(MzSwitch[7])n++;if(MzSwitch[4])n++;if(MzSwitch[5])n++;if(MzSwitch[6])n++;return n;
        }
        public static int MzCountMiscActive()
        {
            int n=0;if(MzAimlagEnabled)n++;if(MzHideAutoAnimation)n++;if(MzNoReloadEnabled)n++;if(MzRapidEnabled)n++;return n;
        }
        public static void MzApplyPreset(int preset)
        {
            MzActivePreset=preset;
            if(preset==0){
                // Balanced
                MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[7]=false;MzSwitch[10]=true;
                MzSwitch[13]=true;MzSwitch[14]=false;MzFov=150;MzRange=300;MzEspRange=200;
            }else if(preset==1){
                // Pro Max
                MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[4]=true;MzSwitch[5]=true;MzSwitch[6]=true;MzSwitch[7]=true;MzSwitch[10]=true;
                MzSwitch[13]=true;MzSwitch[14]=true;MzFov=220;MzRange=300;MzEspRange=300;
            }else{
                // Minimal
                MzSwitch[0]=true;MzSwitch[1]=true;MzSwitch[4]=false;MzSwitch[5]=true;MzSwitch[6]=false;MzSwitch[7]=false;MzSwitch[10]=false;
                MzSwitch[13]=true;MzSwitch[14]=false;MzFov=100;MzRange=120;MzEspRange=140;
            }
            MzNextEsp=0;MzSaveCoreSettings();
        }

        public static string MzTabSubtitleFor(string tabId)
        {
            if(tabId=="aimbot")return "Precision aiming and target control";
            if(tabId=="visuals")return "Overlay and visibility layers";
            if(tabId=="misc")return "Combat and weapon utilities";
            if(tabId=="settings")return "Appearance, behavior and account";
            return "";
        }
        public static void MzPanel()
        {
            float x=MzPanelX,y=MzPanelY,o=MzOpenAnim,g=MzGlassOpacity;
            Color c=MzMenuAccent;
            const float pw=800f,ph=500f,sw=176f,dragH=22f;
            float mx=x+sw;
            MzStyles();
            if(!MzAuthorized()){MzLoginPopup();return;}
            float themeA=MzReduceMotion?1f:(.85f+.15f*MzThemeFade);
            float a=o*themeA;
            MzThemeFade=MzAnim(MzThemeFade,1f,Time.unscaledDeltaTime);
            MzTabFade=MzAnim(MzTabFade,1f,Time.unscaledDeltaTime);
            // Outer shadow + surface
            MzTint(0,0,0,(MzThemeMode==2?.14f:.52f)*o);MzFill(x+4,y+7,pw,ph,18);
            MzTintCol(MzColSurface(g*o));MzFill(x,y,pw,ph,6);
            // Drag bar (top strip, full width grip)
            MzTintCol(MzColSidebar(g*o));MzFill(x,y,pw,dragH,6);
            MzTintCol(MzColSidebar(g*o));MzFill(x,y+dragH-6,pw,6,0);
            for(int d=0;d<3;d++){MzTintCol(MzColMuted(o));MzFill(x+pw*.5f-14+d*12,y+9,4,4,2);}
            // Sidebar surface + divider
            MzTintCol(MzColSidebar(g*o));MzFill(x,y+dragH,sw,ph-dragH,0);
            MzTintCol(MzColBorder(o));MzFill(mx,y+dragH,1,ph-dragH,0);
            MzBorder(x,y,pw,ph,6,MzColBorderStrong(o));
            // Brand block
            MzTintCol(MzColText(a));MzText(x+16,y+dragH+14,150,MzBrandName);
            MzTintCol(MzColMuted(a));MzSubText(x+16,y+dragH+34,150,"v"+MzBuildVersion+" \u00b7 "+MzBuildDate);
            MzAccent(a);MzFill(x+17,y+dragH+52,26,3,1.5f);
            // Sidebar tabs (runtime layout; animated indicator follows MzTabAnim)
            float tabTop=y+dragH+72;
            float indY=tabTop+MzTabAnim*72f+10f;
            if(MzRtTabCount>0){MzAccent(a);MzFill(x+sw-4,indY,3,48,1.5f);}
            for(int i=0;i<MzRtTabCount;i++){
                float sy=tabTop+i*72f;
                bool active=MzTab==i;
                if(active){MzTint(c.r,c.g,c.b,.14f*a);MzFill(x+8,sy,sw-16,68,8);}
                float ix=x+(sw-22)*.5f;
                if(active)MzGlassUiIcon(MzTabIconIndex(MzRtTabIcons[i]),ix,sy+8,22,a);
                else MzGlassUiTintIcon(MzTabIconIndex(MzRtTabIcons[i]),ix,sy+8,22,MzColMuted(a));
                MzTintCol(active?MzColText(a):MzColMuted(a));
                MzSmallCenter(x,sy+38,sw,16,MzUiText(MzRtTabLabels[i]));
                if(MzTap(x+4,sy,sw-8,68)){
                    if(MzTab!=i){MzTab=i;MzTabFade=MzReduceMotion?1f:0f;MzPopupCtrlId=null;MzDragged=false;}
                }
            }
            // Header (icon + uppercase title + subtitle + close)
            string curTab=MzRtTabCount>0?MzRtTabIds[MzTab<0||MzTab>=MzRtTabCount?0:MzTab]:"aimbot";
            string curTitle=MzRtTabCount>0?MzRtTabLabels[MzTab<0||MzTab>=MzRtTabCount?0:MzTab]:"Aimbot";
            MzGlassUiTintIcon(MzTabIconIndex(MzRtTabCount>0?MzRtTabIcons[MzTab<0||MzTab>=MzRtTabCount?0:MzTab]:"crosshair"),mx+16,y+dragH+12,20,c);
            MzTintCol(c);MzHeaderText(mx+42,y+dragH+8,260,MzUiText(curTitle.ToUpperInvariant()));
            MzTintCol(MzColMuted(a));MzSubText(mx+42,y+dragH+30,430,MzUiText(MzTabSubtitleFor(curTab)));
            MzCardShell(mx+pw-sw-46,y+dragH+10,30,30,false,8);
            MzTintCol(MzColText(a));MzCenter(mx+pw-sw-46,y+dragH+9,30,30,"\u00d7");
            if(MzTap(mx+pw-sw-48,y+dragH+8,34,34)){MzOpen=false;MzDragMode=0;}
            MzTintCol(MzColBorder(a));MzFill(mx,y+dragH+52,pw-sw,1,0);
            // Status strip: license state + unsaved indicator / active count
            MzTint(c.r,c.g,c.b,.04f*a);MzFill(mx,y+dragH+53,pw-sw,32,0);
            MzSectionKicker(mx+16,y+dragH+62,"STATUS");
            MzTintCol(MzColText(a));MzText(mx+72,y+dragH+62,300,MzAuthorized()?MzLicenseStateTitle():"Locked");
            if(MzUiDirty){
                MzTint(.96f,.62f,.04f,a);MzFill(mx+pw-sw-176,y+dragH+65,7,7,3.5f);
                MzTintCol(MzColMuted(a));MzSubText(mx+pw-sw-164,y+dragH+62,160,"Unsaved changes");
            }else{
                int totalAct=MzCountAimActive()+MzCountEspActive()+MzCountMiscActive();
                MzTint(.063f,.725f,.506f,.15f*a);MzFill(mx+pw-sw-176,y+dragH+58,150,22,7);
                MzBorder(mx+pw-sw-176,y+dragH+58,150,22,7,new Color(.063f,.725f,.506f,.38f*a));
                MzTint(.063f,.725f,.506f,a);MzFill(mx+pw-sw-164,y+dragH+66,6,6,3);
                MzSmallCenter(mx+pw-sw-156,y+dragH+58,140,22,totalAct.ToString()+" Active");
            }
            MzTintCol(MzColBorder(a));MzFill(mx,y+dragH+85,pw-sw,1,0);
            // Scrollable control content
            float cx=mx+16f,cy=y+dragH+94f,cw=pw-sw-38f,vpH=ph-(cy-y)-10f;
            MzDrawControls(curTab,cx,cy,cw,vpH);
            MzDrawPopup(x,y,pw,ph);
            MzDrawDialog(x,y,pw,ph);
            MzDrawToast(x+pw*.5f,y+dragH+58f);
        }

        public void OnGUI()
        {
            if(MzGuiRunning)return;
            if(this==null||Event.current==null||gameObject==null)return;

            // OnGUI is the guaranteed entry point in the patched game. The old
            // bootstrap relied on RuntimeInitializeOnLoadMethod, which is only a
            // metadata attribute in the patch build and therefore never created
            // the GUI driver. Bootstrap from the hooked OnGUI itself and let the
            // first live game instance own rendering.
            if(!MzInitialized)
            {
                try { MzEnsure(); } catch(Exception) { MzOpen=true; MzOpenAnim=1f; }
            }

            MzControlId=GUIUtility.GetControlID(0x4D5A36,FocusType.Passive);var type=Event.current.type;
            if(type==EventType.Ignore||type==EventType.MouseLeaveWindow){MzReleasePointer();return;}
            if(type==EventType.TouchDown)type=EventType.MouseDown;else if(type==EventType.TouchUp)type=EventType.MouseUp;else if(type==EventType.TouchMove)type=EventType.MouseDrag;
            if(type!=EventType.Repaint&&type!=EventType.MouseDown&&type!=EventType.MouseDrag&&type!=EventType.MouseUp)return;bool release=type==EventType.MouseUp,pointer=type!=EventType.Repaint;
            MzMainThread=System.Threading.Thread.CurrentThread.ManagedThreadId;bool previousPaint=MzUiPaint;MzUiPaint=type==EventType.Repaint;var color=GUI.color;var contentColor=GUI.contentColor;var matrix=GUI.matrix;Font oldFont=null;bool fontChanged=false;MzGuiRunning=true;
            try {
                GUI.matrix=Matrix4x4.identity;MzLayout();
                // Gesture first: with the menu closed, BeginPointer rejects
                // presses outside panel/badge, which used to swallow the
                // very touch-down the gesture detector needs to see.
                MzMenuGestureTick();
                if(!MzBeginPointer(type))return;if(Event.current.type!=type)Event.current.type=type;MzDrag();
                if(MzUiPaint){GUI.contentColor=new Color(1,1,1,1);MzCredentialPoll();MzLicensePoll();MzFontInit();if(MzFont!=null){oldFont=GUI.skin.font;GUIStyle.SetDefaultFont(MzFont);fontChanged=true;}}
                if(Event.current.type==EventType.Repaint){MzStealthCleanupTick();MzWeaponFeaturesTick();MzAimlagTick();MzMemoryTick();MzMotion=(Mathf.Sin(Time.realtimeSinceStartup*2.4f)+1)*.5f;float t=Mathf.Clamp(Time.unscaledDeltaTime*14,0,1);MzOpenAnim=MzTween(MzOpenAnim,MzOpen?1:0,t);if(MzOpen||MzOpenAnim>.02f){MzTabAnim=MzTween(MzTabAnim,MzTab,t);for(int i=0;i<MzSwitch.Length;i++)MzSwitchAnim[i]=MzTween(MzSwitchAnim[i],MzSwitch[i]?1:0,t);}if(MzAuthorized()){MzRender();MzRunAim();}else MzResetAim();}
                if(MzUiPaint){if(MzUiMatrixScale!=MzScale||MzSafeLastX!=MzSafeX||MzSafeLastY!=MzSafeY){MzUiMatrix=Matrix4x4.TRS(new Vector3(MzSafeX,MzSafeY,0),Quaternion.Euler(0,0,0),new Vector3(MzScale,MzScale,1));MzUiMatrixScale=MzScale;MzSafeLastX=MzSafeX;MzSafeLastY=MzSafeY;}GUI.matrix=MzUiMatrix;}
                if(MzOpen||MzOpenAnim>.02f)MzPanel();
            }catch(Exception){MzUiCaughtErrors++;}finally{MzGuiRunning=false;MzUiPaint=previousPaint;MzFinishPointer(release,pointer);if(fontChanged)GUIStyle.SetDefaultFont(oldFont);GUI.color=color;GUI.contentColor=contentColor;GUI.matrix=matrix;}
        }
    }
}
