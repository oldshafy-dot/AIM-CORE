using System;
using UnityEngine;
namespace COW.GamePlay
{
    public partial class SceneEditBoxSelectTool
    {
        public static int MzPeople,MzBots;
        public static string MzPeopleText,MzBotsText;
        public static bool MzCountValid;
        public static string MzCountText;
        public static GUIStyle MzCountStyle;
        public static GUIStyle MzEspStyle;
        public static string[] MzFullNames,MzShortNames;
        public static string MzCachedName(string name,int slot)
        {
            if(name==null)return null;if(MzFullNames==null){MzFullNames=new string[16];MzShortNames=new string[16];}
            if(!String.Equals(MzFullNames[slot],name)){MzFullNames[slot]=name;MzShortNames[slot]=name.Length>24?name.Substring(0,24):name;}return MzShortNames[slot];
        }
        // Publish only actors whose current projected ESP emitted geometry/text.
        // The renderer already bounds actor work; do not scan the roster again.
        public static void MzCommitCounts(int people,int bots)
        {
            bool changed=MzCountText==null||people!=MzPeople||bots!=MzBots;
            if(MzPeopleText==null||people!=MzPeople){MzPeople=people;MzPeopleText="Người chơi: "+people.ToString();}
            if(MzBotsText==null||bots!=MzBots){MzBots=bots;MzBotsText="Bot: "+bots.ToString();}
            if(changed)MzCountText=people==0&&bots==0?"Clear":"Người "+people.ToString()+"   ·   Bot "+bots.ToString();
            MzCountValid=true;
        }
        public static void MzResetCounts()
        {
            MzCountValid=false;MzCountText=null;MzPeopleText=null;MzBotsText=null;MzPeople=0;MzBots=0;
        }
        public static void MzEspStyles()
        {
            if(MzEspStyle!=null)return;var style=new GUIStyle();style.fontSize=12;style.wordWrap=false;style.alignment=TextAnchor.MiddleCenter;style.normal.textColor=new Color(1,1,1,1);MzEspStyle=style;
        }
        public static void MzCountHud()
        {
            if(!MzEnemyCounterEnabled||!MzSwitch[0]||!MzFeatureAllowed(FEAT_ESP_VISUALS)||!MzCountValid)return;
            int total=MzPeople+MzBots;
            float width=MzBots>0?104:62,height=24,x=Screen.width*.5f-width*.5f,y=56;
            MzTint(0,0,0,.3f);MzFill(x+1,y+2,width,height,12);
            MzTintCol(MzColSidebar(.88f));MzFill(x,y,width,height,12);
            MzBorder(x,y,width,height,12,new Color(1,1,1,.08f));
            MzAccent(1f);MzFill(x+10,y+8.5f,7,7,3.5f);
            if(MzCountStyle==null){var style=new GUIStyle();style.fontSize=15;style.alignment=TextAnchor.MiddleLeft;style.normal.textColor=new Color(1,1,1,1);MzCountStyle=style;}
            else MzCountStyle.fontSize=15;
            string label=total.ToString()+(MzBots>0?"  \u00b7  "+MzBots+" bot":"");
            GUI.Label(new Rect(x+22,y,width-26,height),label,MzCountStyle);
        }
    }
}
