using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static CGKJLKPMGDJ MzChangedAim;
        public static Player MzAimOwner;
        public static GameObject MzAppliedObject;
        public static Collider MzAppliedCollider;
        public static GameObject MzOldAimObject;
        public static Collider MzOldAimCollider;
        public static Vector3 MzOldHpc,MzOldDoj,MzOldDirection,MzOldOrigin,MzOldOnm,MzAppliedPoint,MzAppliedDirection,MzAppliedOrigin;
        public static LKOOALMKJND MzOldDkp,MzAppliedHitType;
        public static short MzOldClo;
        public static bool MzOldEfm,MzOldCeo;
        public static long MzChanceSeed;
        public static int MzChanceFrame;
        public static bool MzChanceAccepted;
        // One head/body choice per game frame. Repeated getter reads cannot
        // re-roll the same frame; a body outcome is an explicit body hit route.
        public static bool MzSilentHeadAllowed()
        {
            float chance=Mathf.Clamp(MzHeadChance,0,100);if(chance>=100)return true;if(chance<=0)return false;int frame=Time.frameCount;
            if(frame!=MzChanceFrame){MzChanceFrame=frame;if(MzChanceSeed==0)MzChanceSeed=1;MzChanceSeed=(MzChanceSeed*48271)%2147483647;MzChanceAccepted=MzChanceSeed%100<chance;}return MzChanceAccepted;
        }
        public static bool MzEnemy(Player p){return p!=null&&!p.IsLocalPlayer()&&p.CurHP>0&&!p.IsDieing&&!p.IsLocalTeammate(false)&&!p.IsLocalTeammate(true)&&p.gameObject!=null&&p.gameObject.activeInHierarchy&&p.RootTransform!=null&&p.GetHeadTF()!=null;}
        public static bool MzProject(Camera cam,Vector3 world,out Vector2 screen){screen=new Vector2();if(!MzPoint(world))return false;Vector3 p=cam.WorldToScreenPoint(MzDrawingEsp?world+MzEspVisualShift:world);if(!MzPoint(p)||p.z<=0)return false;screen.x=p.x;screen.y=(MzBuilding?MzEspHeight:Screen.height)-p.y;return true;}
        public static void MzWorldLine(Camera cam,Vector3 a,Vector3 b,float width){Vector2 x,y;if(MzProject(cam,a,out x)&&MzProject(cam,b,out y))MzLine(x.x,x.y,y.x,y.y,width);}
        public static void MzBone(Camera cam,Transform a,Transform b){if(a!=null&&b!=null)MzWorldLine(cam,a.position,b.position,1.5f);}
        public static void MzBox(float x,float y,float w,float h)
        {
            // Corner-only box (reference style): thin brackets at the 4 corners.
            float bw=1.35f*MzEspLineWidthScale();
            float cw=Mathf.Clamp(w/6f,5f,30f),ch=Mathf.Clamp(h/6f,5f,30f);
            MzLine(x,y,x+cw,y,bw);MzLine(x,y,x,y+ch,bw);
            MzLine(x+w-cw,y,x+w,y,bw);MzLine(x+w,y,x+w,y+ch,bw);
            MzLine(x,y+h,x+cw,y+h,bw);MzLine(x,y+h-ch,x,y+h,bw);
            MzLine(x+w-cw,y+h,x+w,y+h,bw);MzLine(x+w,y+h-ch,x+w,y+h,bw);
        }
        // Fixed screen-coordinate scratch space: no Player/Transform survives a sample.
        public static float[] MzProjectedX,MzProjectedY;
        public static bool[] MzProjectedValid;
        public static string[] MzDistanceLabels;
        public static void MzProjectionScratch()
        {
            if(MzProjectedX!=null)return;MzProjectedX=new float[11];MzProjectedY=new float[11];MzProjectedValid=new bool[11];
        }
        public static void MzProjectSlot(Camera camera,int slot,Vector3 world)
        {
            Vector2 point;bool valid=MzProject(camera,world,out point);MzProjectedValid[slot]=valid;if(valid){MzProjectedX[slot]=point.x;MzProjectedY[slot]=point.y;}
        }
        public static void MzBoneSlot(Camera camera,int slot,Transform bone)
        {
            MzProjectedValid[slot]=false;if(MzDrawingEsp&&MzLagEspSlot>=0&&MzLagBoneValid!=null){int frozen=MzLagEspSlot*11+slot;if(MzLagBoneValid[frozen])MzProjectSlot(camera,slot,MzLagBones[frozen]);return;}if(bone!=null)MzProjectSlot(camera,slot,bone.position);
        }
        public static void MzProjectedEdge(int first,int second)
        {
            var valid=MzProjectedValid;if(!valid[first]||!valid[second])return;var x=MzProjectedX;var y=MzProjectedY;MzLine(x[first],y[first],x[second],y[second],1.35f*MzEspLineWidthScale());
        }
        public static string MzDistanceLabel(float distance)
        {
            if(MzDistanceLabels==null)MzDistanceLabels=new string[501];int value=(int)Mathf.Clamp(distance,0,500);var labels=MzDistanceLabels;
            if(labels[value]==null)labels[value]=value.ToString()+" m";return labels[value];
        }
        public static void MzBox3D(Camera cam,Vector3 root,Vector3 head)
        {
            MzProjectionScratch();float half=Mathf.Clamp((head.y-root.y)*.22f,.15f,1);
            MzProjectSlot(cam,0,new Vector3(root.x-half,root.y,root.z-half));MzProjectSlot(cam,1,new Vector3(root.x+half,root.y,root.z-half));
            MzProjectSlot(cam,2,new Vector3(root.x+half,root.y,root.z+half));MzProjectSlot(cam,3,new Vector3(root.x-half,root.y,root.z+half));
            MzProjectSlot(cam,4,new Vector3(root.x-half,head.y,root.z-half));MzProjectSlot(cam,5,new Vector3(root.x+half,head.y,root.z-half));
            MzProjectSlot(cam,6,new Vector3(root.x+half,head.y,root.z+half));MzProjectSlot(cam,7,new Vector3(root.x-half,head.y,root.z+half));
            MzProjectedEdge(0,1);MzProjectedEdge(1,2);MzProjectedEdge(2,3);MzProjectedEdge(3,0);MzProjectedEdge(4,5);MzProjectedEdge(5,6);MzProjectedEdge(6,7);MzProjectedEdge(7,4);MzProjectedEdge(0,4);MzProjectedEdge(1,5);MzProjectedEdge(2,6);MzProjectedEdge(3,7);
        }
        public static void MzSkeleton(Camera cam,Player player,Vector2 head,Vector2 root)
        {
            MzProjectionScratch();MzProjectedX[0]=head.x;MzProjectedY[0]=head.y;MzProjectedX[1]=root.x;MzProjectedY[1]=root.y;MzProjectedValid[0]=true;MzProjectedValid[1]=true;
            MzBoneSlot(cam,2,player.NeckBone);MzBoneSlot(cam,3,player.ArmBoneLeft);MzBoneSlot(cam,4,player.HandBoneLeft);MzBoneSlot(cam,5,player.ArmBoneRight);MzBoneSlot(cam,6,player.HandBoneRight);
            MzBoneSlot(cam,7,player.LegBoneLeft);MzBoneSlot(cam,8,player.FootBoneLeft);MzBoneSlot(cam,9,player.LegBoneRight);MzBoneSlot(cam,10,player.FootBoneRight);
            MzProjectedEdge(0,2);MzProjectedEdge(2,1);MzProjectedEdge(2,3);MzProjectedEdge(3,4);MzProjectedEdge(2,5);MzProjectedEdge(5,6);MzProjectedEdge(1,7);MzProjectedEdge(7,8);MzProjectedEdge(1,9);MzProjectedEdge(9,10);
        }
        public static void MzSampleEsp()
        {
            MzEspCacheInit();if(MzEspSlotPlayers!=null&&MzEspPrevPlayers!=null)for(int pi=0;pi<16;pi++){MzEspPrevPlayers[pi]=MzEspSlotPlayers[pi];MzEspPrevVisible[pi]=MzEspSlotVisible[pi];MzEspPrevShown[pi]=MzEspSlotShown[pi];}
            MzEspCacheClear();MzSampledPlayers=0;MzLagEspSlot=-1;MzEspCandCount=0;
            try{
                var camera=MzEspCamera;var match=MzEspMatch;if(camera==null||match==null||!MzSwitch[0]||!MzFeatureAllowed(FEAT_ESP_VISUALS))return;
                Vector3 origin=camera.transform.position;if(!MzPoint(origin))return;var players=match.ILPNGCMEFFI();if(players==null)return;
                Player localRef=null;Vector3 localRootPos=new Vector3();bool haveLocalRoot=false;
                try{localRef=COW.GameFacade.GetLocalPlayerOrObServer();if(localRef!=null&&localRef.RootTransform!=null){localRootPos=localRef.RootTransform.position;haveLocalRoot=MzPoint(localRootPos);}}catch(Exception){}
                int count=players.Count;if(count>128)count=128;
                int people=0,bots=0;int maxVisible=16;
                bool needGeometry=MzSwitch[1]||MzSwitch[4]||MzSwitch[5]||MzSwitch[6]||MzSwitch[7]||MzSwitch[8]||MzSwitch[9]||MzSwitch[10];
                bool needLos=MzSwitch[7]||MzSwitch[10];
                // Pass 1: collect eligible actors (filters + counts), nearest first.
                for(int i=0;i<count;i++){
                    try{
                        if(i>=players.Count)break;var player=players[i] as Player;
                        if(player==null||player.IsLocalPlayer()||player.IsLocalTeammate(false)||player.IsLocalTeammate(true))continue;
                        if(localRef!=null&&player==localRef)continue;
                        var obj=player.gameObject;if(obj==null||!obj.activeInHierarchy)continue;
                        bool knocked=player.IsDieing;int hp=player.CurHP;
                        if(hp<=0&&!knocked&&!player.IsClientBot)continue;
                        var rootTf=player.RootTransform;if(rootTf==null)continue;
                        Vector3 root=rootTf.position,head=root;
                        if(knocked)head=root+new Vector3(0,.75f,0);
                        else{var headTf=player.GetHeadTF();head=headTf!=null?headTf.position:root+new Vector3(0,1.55f,0);}
                        if(!MzPoint(root)||!MzPoint(head))continue;
                        if(haveLocalRoot){Vector3 ld=root-localRootPos;float ld2=ld.x*ld.x+ld.y*ld.y+ld.z*ld.z;if(MzFinite(ld2)&&ld2<0.16f)continue;}
                        float distance=Vector3.Distance(root,origin);if(!MzFinite(distance)||distance>MzEspRange||distance<0.8f)continue;
                        if(!knocked){if(player.IsClientBot)bots++;else people++;}
                        if(!needGeometry||MzEspCandCount>=128)continue;
                        int c=MzEspCandCount++;MzEspCandPlayers[c]=player;MzEspCandRoots[c]=root;MzEspCandHeads[c]=head;MzEspCandHp[c]=hp;MzEspCandKnocked[c]=knocked;
                        float effDist=distance;
                        if(MzEspPrevPlayers!=null)for(int pp=0;pp<16;pp++)if(MzEspPrevPlayers[pp]==player){effDist=distance*.85f;break;}
                        MzEspCandDist[c]=effDist;
                    }catch(Exception){}
                }
                // Insertion sort candidates by distance ascending (nearest cached first).
                for(int i=1;i<MzEspCandCount;i++){
                    Player kp=MzEspCandPlayers[i];Vector3 kr=MzEspCandRoots[i],kh=MzEspCandHeads[i];int khp=MzEspCandHp[i];bool kk=MzEspCandKnocked[i];float kd=MzEspCandDist[i];
                    int j=i-1;
                    while(j>=0&&MzEspCandDist[j]>kd){
                        MzEspCandPlayers[j+1]=MzEspCandPlayers[j];MzEspCandRoots[j+1]=MzEspCandRoots[j];MzEspCandHeads[j+1]=MzEspCandHeads[j];MzEspCandHp[j+1]=MzEspCandHp[j];MzEspCandKnocked[j+1]=MzEspCandKnocked[j];MzEspCandDist[j+1]=MzEspCandDist[j];
                        j--;
                    }
                    MzEspCandPlayers[j+1]=kp;MzEspCandRoots[j+1]=kr;MzEspCandHeads[j+1]=kh;MzEspCandHp[j+1]=khp;MzEspCandKnocked[j+1]=kk;MzEspCandDist[j+1]=kd;
                }
                // Pass 2: cache nearest maxVisible (projection, lag pose, offscreen).
                for(int c=0;c<MzEspCandCount&&MzEspCacheCount<maxVisible;c++){
                    try{
                        var player=MzEspCandPlayers[c];bool knocked=MzEspCandKnocked[c];int hp=MzEspCandHp[c];
                        Vector3 root=MzEspCandRoots[c],head=MzEspCandHeads[c];float distance=MzEspCandDist[c];
                        if(!knocked){MzLagEspSlot=MzLagFind(player);if(MzLagEspSlot>=0){root=MzLagBones[MzLagEspSlot*11+1];head=MzLagHeads[MzLagEspSlot];}}
                        Vector2 feet,top;
                        bool rootProj=MzProject(camera,root,out feet);
                        bool rootOut=!rootProj||feet.x<-40||feet.x>Screen.width+40||feet.y<-40||feet.y>Screen.height+40;
                        bool projected=rootProj;
                        bool fullyOutside=false;
                        if(projected&&!knocked){
                            if(!MzProject(camera,head,out top))projected=false;
                            else{
                                float h0=feet.y-top.y,w0=h0*.5f,x0=(feet.x+top.x)*.5f-w0*.5f;
                                if(!MzFinite(h0)||h0<=2||h0>Screen.height*5)projected=false;
                                else if(x0+w0<0||x0>Screen.width||feet.y<0||top.y>Screen.height)fullyOutside=true;
                            }
                        }
                        if(!projected||fullyOutside){
                            // Indicators only when the ROOT itself is off-screen
                            // (edges), never for a visible root with off head.
                            if(rootOut&&MzSwitch[3])MzEspStoreOffscreen(root,head,distance,needLos&&!MzLosBlocked(origin,head,player));
                            continue;
                        }
                        int actor=MzEspCacheCount;MzEspCacheActor(player,actor,root,head,hp,distance);
                        {bool rawVis=!needLos||!MzLosBlocked(origin,head,player);bool shownVis=rawVis;
                         if(MzEspPrevPlayers!=null)for(int pp=0;pp<16;pp++){if(MzEspPrevPlayers[pp]==player){if(MzEspPrevVisible[pp]!=rawVis)shownVis=MzEspPrevShown[pp];break;}}
                         MzEspVisible[actor]=shownVis;if(MzEspSlotVisible!=null){MzEspSlotVisible[actor]=rawVis;MzEspSlotShown[actor]=shownVis;}}
                        MzEspCacheCount++;MzSampledPlayers=MzEspCacheCount;
                    }catch(Exception){}
                }
                MzEspSampleVersion++;MzEspSampleTime=Time.realtimeSinceStartup;
                MzCommitCounts(people,bots);
            }catch(Exception){}finally{MzLagEspSlot=-1;}
        }
        public static Player MzPickTarget()
        {
            if(!MzOnMainThread())return null;
            var cam=Camera.main;var match=COW.GameFacade.CurrentMatch();if(cam==null||match==null){MzLockClear();MzDropTarget();return null;}var cameraTransform=cam.transform;if(cameraTransform==null){MzLockClear();MzDropTarget();return null;}
            Vector3 origin=cameraTransform.position;if(!MzPoint(origin)){MzLockClear();MzDropTarget();return null;}var list=match.ILPNGCMEFFI();if(list==null){MzLockClear();MzDropTarget();return null;}
            bool visCheck=MzVisibilityOn();
            float radius=MzEffectiveFov(),radiusSq=radius*radius,rangeSquared=MzRange*MzRange,now=Time.realtimeSinceStartup;
            float cx=Screen.width*.5f,cy=Screen.height*.5f;
            MzCandClear();
            Player locked=MzLockPlayer;bool lockSeen=false;float lockScore=Single.MaxValue;float lockDist=Single.MaxValue;Vector3 lockPoint=new Vector3();Vector2 lockScreen=new Vector2();
            bool byHealth=MzGetTargetMode()==1;
            int count=list.Count;if(count>128)count=128;
            for(int i=0;i<count;i++){
                try{
                    var p=list[i] as Player;if(p==null||p.IsLocalPlayer())continue;
                    var obj=p.gameObject;if(obj==null||!obj.activeInHierarchy||p.CurHP<=0||p.IsDieing||p.IsLocalTeammate(false)||p.IsLocalTeammate(true))continue;
                    var root=p.RootTransform;if(root==null)continue;
                    Vector3 point=MzLiveAimPoint(p);if(!MzPoint(point))continue;
                    Vector3 position=root.position;float rx=position.x-origin.x,ry=position.y-origin.y,rz=position.z-origin.z,range=rx*rx+ry*ry+rz*rz;if(!MzFinite(range)||range>rangeSquared)continue;
                    Vector2 screen;if(!MzProject(cam,MzLagSelectPoint(p,point),out screen))continue;float dx=screen.x-cx,dy=screen.y-cy,distance=dx*dx+dy*dy;
                    float score=byHealth?(float)p.CurHP*100000f+distance:distance;
                    if(p==locked){lockSeen=true;lockScore=score;lockDist=distance;lockPoint=point;lockScreen=screen;}
                    if(distance<=radiusSq)MzCandOffer(p,point,screen,score);
                }catch(Exception){}
            }
            // Sticky lock: keep the current target while it stays valid and
            // inside an extended FOV, unless a clearly better visible target
            // appears after the minimum hold time.
            Player chosen=null;Vector3 chosenPoint=new Vector3();Vector2 chosenScreen=new Vector2();float chosenScore=Single.MaxValue;
            if(locked!=null&&lockSeen&&lockDist<=radiusSq*2.25f&&MzEnemy(locked)&&(!visCheck||!MzLosBlocked(origin,lockPoint,locked))){
                chosen=locked;chosenPoint=lockPoint;chosenScreen=lockScreen;chosenScore=lockScore;
            }
            Player firstVisible=null;Vector3 firstPoint=new Vector3();Vector2 firstScreen=new Vector2();float firstScore=Single.MaxValue;
            for(int i=0;i<4;i++){
                var cand=MzCandPlayers[i];if(cand==null)continue;
                if(!visCheck||!MzLosBlocked(origin,MzCandPoints[i],cand)){firstVisible=cand;firstPoint=MzCandPoints[i];firstScreen=MzCandScreens[i];firstScore=MzCandScores[i];break;}
                // Edge lock: aim point covered but a body fire-collider point is
                // exposed beside the cover — lock onto the exposed part.
                // Skipped at 100% head: silently body-locking there is what
                // turned intended head shots into body hits.
                if(MzTargetPart==0&&MzHeadChance>=100f)continue;
                Collider edgeCol;Vector3 edgePoint;
                if(MzBodyHit(cand,out edgeCol,out edgePoint)&&MzPoint(edgePoint)&&!MzLosBlocked(origin,edgePoint,cand)){firstVisible=cand;firstPoint=edgePoint;firstScreen=MzCandScreens[i];firstScore=MzCandScores[i];break;}
            }
            if(chosen!=null){
                float age=now-MzLockSince;
                bool better=byHealth?firstScore<chosenScore-1f:firstScore<chosenScore*.7f;
                if(age>=MzLockMinHold&&firstVisible!=null&&firstVisible!=chosen&&better){chosen=firstVisible;chosenPoint=firstPoint;chosenScreen=firstScreen;chosenScore=firstScore;}
            }else if(firstVisible!=null){chosen=firstVisible;chosenPoint=firstPoint;chosenScreen=firstScreen;chosenScore=firstScore;}
            if(chosen==null){MzLockClear();MzDropTarget();return null;}
            MzTrackPoint(chosen,chosenPoint);
            MzAimTarget=chosen;MzAimMatch=match;MzAimCamera=cam;MzAimOrigin=origin;MzAimStamp=now;MzAimLagSlot=MzLagFind(chosen);MzAimScreen=chosenScreen;MzLockScore=chosenScore;
            MzAimPoint=MzLeadPoint(chosenPoint,origin);
            return chosen;
        }
        public static float MzSmoothFactor()
        {
            int v=MzSmoothVal;if(v<=0)return 1f;
            float f=1f-(v/100f)*.92f;
            return f<.08f?.08f:f;
        }
        // Rotate the aim toward the picked point by a clamped factor of the
        // remaining angle (1 = snap, small = smooth slide). Used by Aimbot
        // (slider factor) and Legit Aim (fixed .35 slide while firing).
        public static void MzRotateToward(Player local,float factor)
        {
            try{
                var cam=Camera.main;if(cam==null||cam.transform==null||local==null)return;
                Vector3 desired=MzAimPoint-MzAimOrigin;
                float dl=Mathf.Sqrt(desired.x*desired.x+desired.y*desired.y+desired.z*desired.z);
                if(!MzFinite(dl)||dl<.001f)return;
                desired=new Vector3(desired.x/dl,desired.y/dl,desired.z/dl);
                Vector3 cur=cam.transform.forward;
                float cl=Mathf.Sqrt(cur.x*cur.x+cur.y*cur.y+cur.z*cur.z);
                if(!MzFinite(cl)||cl<.001f)return;
                cur=new Vector3(cur.x/cl,cur.y/cl,cur.z/cl);
                Vector3 nd=new Vector3(cur.x+(desired.x-cur.x)*factor,cur.y+(desired.y-cur.y)*factor,cur.z+(desired.z-cur.z)*factor);
                float nl=Mathf.Sqrt(nd.x*nd.x+nd.y*nd.y+nd.z*nd.z);
                if(!MzFinite(nl)||nl<.001f)return;
                nd=new Vector3(nd.x/nl,nd.y/nl,nd.z/nl);
                local.SetAimRotation(Quaternion.LookRotation(nd),true);
            }catch(Exception){}
        }
        public static void MzRunAim()
        {
            if(!MzOnMainThread()||MzAimRunning||MzSilentRunning)return;MzAimRunning=true;
            try {
                MzAutoInputTick();
                if(!MzInitialized||(!MzSwitch[11]&&!MzSwitch[12]&&!MzSwitch[15]&&!MzLagScope())){MzResetAim();return;}
                var local=COW.GameFacade.GetLocalPlayerOrObServer();if(local==null||!local.IsLocalPlayer()){MzResetAim();return;}var localObject=local.gameObject;
                if(localObject==null||!localObject.activeInHierarchy||local.RootTransform==null||local.CurHP<=0||local.IsDieing){MzResetAim();return;}
                bool firing=local.IsFiring();
                int frame=Time.frameCount;if(MzAimFrame==frame)return;MzAimFrame=frame;MzRestoreSilent();
                // Keep a fresh silent snapshot while idle: the first weapon getter
                // can precede this frame's OnGUI after the trigger is pressed.
                float idleAge=Time.realtimeSinceStartup-MzAimStamp;
                if(!firing&&!MzSwitch[15]&&!MzLagScope()&&MzAimTarget!=null&&idleAge>=0&&idleAge<.1f&&System.Object.ReferenceEquals(COW.GameFacade.CurrentMatch(),MzAimMatch)&&Camera.main==MzAimCamera&&!MzAimTarget.IsDieing&&MzAimTarget.CurHP>0)return;
                if(MzPickTarget()==null){MzAutoState=1;MzStopAuto();return;}
                if(MzSwitch[15]&&MzFeatureAllowed(FEAT_AUTO_FIRE)){MzAutoTick(local);return;}else MzStopAuto();
                if(MzLagAimBridge()){MzLagDispatch=true;try{MzSilent(local,local.FDMIEDDNCEC);}finally{MzLagDispatch=false;}}
                if(!firing)return;
                if(MzSwitch[14]&&MzFeatureAllowed(FEAT_TARGET_LINE)){MzTint(1,.76f,.3f,1);MzLine(Screen.width*.5f,Screen.height*.5f,MzAimScreen.x,MzAimScreen.y,1.5f);}
                if(MzSwitch[11]&&MzAimbotAllowed()&&MzHeldGunOk(local)){
                    // Full-power aimbot: instant snap to the picked point
                    // (Head select = head point), lead handled in pick.
                    Vector3 direction=MzAimPoint-MzAimOrigin;float length=direction.x*direction.x+direction.y*direction.y+direction.z*direction.z;if(MzPoint(direction)&&MzFinite(length)&&length>.0001f&&MzAimTarget!=null)MzRotateToward(local,Mathf.Clamp(MzSmoothFactor(),.35f,1f));
                }
            }catch(Exception){MzResetAim();}finally{MzAimRunning=false;}
        }
        public static bool MzSame(Vector3 a,Vector3 b){return a.x==b.x&&a.y==b.y&&a.z==b.z;}
        public static bool MzSilentApplied(CGKJLKPMGDJ a)
        {
            return a!=null&&System.Object.ReferenceEquals(a.JHAINOBIFMA,MzAppliedObject)&&System.Object.ReferenceEquals(a.JINDNOFABKB,MzAppliedCollider)&&MzSame(a.HPCOJHGFEEG,MzAppliedPoint)&&MzSame(a.DOJDNHCGFGK,MzAppliedPoint)&&MzSame(a.HLDECMJFKJK,MzAppliedDirection)&&MzSame(a.EKPLMDDKOGB,MzAppliedOrigin)&&MzSame(a.ONMKMEGMHOL,MzAppliedOrigin)&&a.DKPDBLLJEAA==MzAppliedHitType&&!a.EFMBNPNFGHM&&!a.CEOKOILBODN&&a.CLOLKHNMNEK==0;
        }
        public static void MzRestoreSilent()
        {
            try {
                var a=MzChangedAim;
                // Restore each field only while it is still our value. A native
                // rewrite of one field must not leave all other owned values stuck.
                if(a!=null&&MzAimOwner!=null&&System.Object.ReferenceEquals(MzAimOwner.FDMIEDDNCEC,a)){
                    if(System.Object.ReferenceEquals(a.JHAINOBIFMA,MzAppliedObject))a.JHAINOBIFMA=MzOldAimObject!=null?MzOldAimObject:null;
                    if(System.Object.ReferenceEquals(a.JINDNOFABKB,MzAppliedCollider))a.JINDNOFABKB=MzOldAimCollider!=null?MzOldAimCollider:null;
                    if(MzSame(a.HPCOJHGFEEG,MzAppliedPoint))a.HPCOJHGFEEG=MzOldHpc;if(MzSame(a.DOJDNHCGFGK,MzAppliedPoint))a.DOJDNHCGFGK=MzOldDoj;
                    if(MzSame(a.HLDECMJFKJK,MzAppliedDirection))a.HLDECMJFKJK=MzOldDirection;if(MzSame(a.EKPLMDDKOGB,MzAppliedOrigin))a.EKPLMDDKOGB=MzOldOrigin;if(MzSame(a.ONMKMEGMHOL,MzAppliedOrigin))a.ONMKMEGMHOL=MzOldOnm;
                    if(a.DKPDBLLJEAA==MzAppliedHitType)a.DKPDBLLJEAA=MzOldDkp;if(!a.EFMBNPNFGHM)a.EFMBNPNFGHM=MzOldEfm;if(!a.CEOKOILBODN)a.CEOKOILBODN=MzOldCeo;if(a.CLOLKHNMNEK==0)a.CLOLKHNMNEK=MzOldClo;
                }
            }catch(Exception){}finally{MzChangedAim=null;MzAimOwner=null;MzOldAimObject=null;MzOldAimCollider=null;MzAppliedObject=null;MzAppliedCollider=null;MzSilentFrame=-1;}
        }
        public static void MzSilent(Player local,CGKJLKPMGDJ result)
        {
            // The weapon getter may run many times or from worker threads. Never
            // discover targets or call camera APIs here. Consume one short-lived
            // snapshot prepared by the driver's main-thread repaint instead.
            if(!MzInitialized||!MzOnMainThread()||MzSilentRunning||(MzAimRunning&&!MzAutoDispatch&&!MzLagDispatch)||MzRendering)return;
            if(!MzSwitch[12]&&!MzSwitch[15]&&!MzLagScope()&&MzChangedAim==null)return;MzSilentRunning=true;
            try {
                if(local==null||!local.IsLocalPlayer())return;var localObject=local.gameObject;bool lag=MzLagAimBridge();
                if(!MzAuthorized()||(!MzSwitch[12]&&!MzSwitch[15]&&!lag)||result==null||localObject==null||!localObject.activeInHierarchy||local.RootTransform==null||local.CurHP<=0||local.IsDieing){MzRestoreSilent();MzDropTarget();return;}
                // Server kill-switch is authoritative on every path,
                // including autofire-dispatched and lag-bridge shots.
                if(!MzSilentAllowed()){MzRestoreSilent();return;}
                // First-shot fix: the weapon getter itself is the firing signal.
                // Do not also require IsFiring() (it can still be false on the
                // first bullet); a fresh pre-lock snapshot is enough.
                if(!MzAutoDispatch&&!lag&&MzAimTarget==null){MzRestoreSilent();return;}
                // Glow-wall/grenade fix: never redirect a throwable's aiming
                // info. Silent only applies while a firearm is held.
                if(!MzHeldGunOk(local)){MzRestoreSilent();return;}
                bool preferHead=MzTargetPart==0&&MzSilentHeadAllowed();
                int frame=Time.frameCount;var target=MzAimTarget;float age=Time.realtimeSinceStartup-MzAimStamp;
                if(age<0||age>.35f||frame-MzAimFrame>12||target==null||!System.Object.ReferenceEquals(COW.GameFacade.CurrentMatch(),MzAimMatch)){MzRestoreSilent();MzDropTarget();return;}
                var obj=target.gameObject;var head=target.GetHeadTF();
                if(obj==null||!obj.activeInHierarchy||head==null||target.CurHP<=0||target.IsDieing||target.IsLocalTeammate(false)||target.IsLocalTeammate(true)){MzRestoreSilent();MzDropTarget();return;}
                if(MzSilentFrame==frame&&MzSilentWasHead==preferHead&&MzAppliedCollider!=null&&(preferHead?target.HeadCollider==MzAppliedCollider:MzAppliedCollider.enabled)&&System.Object.ReferenceEquals(result,MzChangedAim)&&MzSilentApplied(result))return;MzRestoreSilent();
                Collider collider;Vector3 point;
                if(preferHead){collider=target.HeadCollider;point=MzLagLivePoint(target,MzHeadPoint(target));}
                else {if(!MzBodyHit(target,out collider,out point))return;
                    if(MzTargetPart==1){var neck=target.NeckBone;if(neck==null)return;
                        Vector3 neckPoint=MzLagLivePoint(target,neck.position);if(!MzPoint(neckPoint))return;point=neckPoint;}}

                Vector3 origin=local.AimStartPostion;
                if(!MzPoint(point)||!MzPoint(origin)||collider==null)return;
                // Visibility Check: re-validate LOS from the weapon origin at
                // fire time and release the lock if cover intervened.
                if(MzVisibilityOn()&&MzLosBlocked(origin,point,target)){
                    // At 100% head the user asked for head-only: never
                    // silently downgrade this shot to a body edge hit.
                    if(preferHead&&MzHeadChance>=100f){MzRestoreSilent();MzDropTarget();MzLockClear();return;}
                    // Edge lock at fire time: head/aim point covered by the
                    // wall edge, but a body point beside it is exposed.
                    Collider edgeCol2;Vector3 edgePoint2;
                    if(MzBodyHit(target,out edgeCol2,out edgePoint2)&&MzPoint(edgePoint2)&&!MzLosBlocked(origin,edgePoint2,target)){collider=edgeCol2;point=edgePoint2;preferHead=false;}
                    else{MzRestoreSilent();MzDropTarget();MzLockClear();return;}
                }
                {Vector3 predictedPoint=MzLeadPoint(point,origin);point=MzLedColliderPoint(origin,point,predictedPoint,target,collider);}
                Vector3 delta=point-origin;float length=delta.x*delta.x+delta.y*delta.y+delta.z*delta.z;if(!MzPoint(point)||!MzFinite(length)||length<=.0001f)return;Vector3 direction=Vector3.Normalize(delta);if(!MzPoint(direction))return;MzSilentWasHead=preferHead;
                // Anti-detection bound: never redirect a shot whose target is
                // far off the real crosshair (>25 degrees). Server-side aim
                // validation flags impossible-angle hits far more readily
                // than tracking errors on near-crosshair targets.
                try{ var cam2=Camera.main; if(cam2!=null&&cam2.transform!=null){ Vector3 fwd=cam2.transform.forward; float fl2=MzVecLen(fwd); if(fl2>0){ float dot=(fwd.x*direction.x+fwd.y*direction.y+fwd.z*direction.z)/fl2; if(dot<0.9063f){MzRestoreSilent();return;} } } }catch(Exception){}
                MzChangedAim=result;MzAimOwner=local;MzAppliedObject=obj;MzAppliedCollider=collider;MzOldAimObject=result.JHAINOBIFMA;MzOldAimCollider=result.JINDNOFABKB;MzOldHpc=result.HPCOJHGFEEG;MzOldDoj=result.DOJDNHCGFGK;MzOldDirection=result.HLDECMJFKJK;MzOldOrigin=result.EKPLMDDKOGB;MzOldOnm=result.ONMKMEGMHOL;MzOldDkp=result.DKPDBLLJEAA;MzOldEfm=result.EFMBNPNFGHM;MzOldCeo=result.CEOKOILBODN;MzOldClo=result.CLOLKHNMNEK;MzAppliedPoint=point;MzAppliedOrigin=origin;MzAppliedDirection=direction;
                result.JHAINOBIFMA=obj;result.JINDNOFABKB=collider;result.HPCOJHGFEEG=point;result.DOJDNHCGFGK=point;result.HLDECMJFKJK=direction;result.EKPLMDDKOGB=origin;result.ONMKMEGMHOL=origin;MzAppliedHitType=preferHead?LKOOALMKJND.Head:LKOOALMKJND.Body;result.DKPDBLLJEAA=MzAppliedHitType;result.EFMBNPNFGHM=false;result.CEOKOILBODN=false;result.CLOLKHNMNEK=0;MzSilentFrame=frame;
            }catch(Exception){MzRestoreSilent();MzDropTarget();}finally{MzSilentRunning=false;}
        }
    }
}
