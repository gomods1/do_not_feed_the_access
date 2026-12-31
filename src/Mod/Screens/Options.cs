using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        readonly Preferences options=new Preferences();
        string SettingsFile {get{return Path.Combine(Log.Dir,"preferences.txt");}}
        void ReadOptions() {
            try {options.Read(SettingsFile);}
            catch(Exception e){Log.Info("Reading settings "+e.Message);}
            Speech.Braille=options.Braille;Words.Whole=options.Whole;
        }
        void SaveOptions() {
            Speech.Braille=options.Braille;Words.Whole=options.Whole;
            try {options.Save(SettingsFile);}
            catch(Exception e){Log.Info("Saving settings "+e.Message);Say(L("saveFailed"));}
        }
        void Toggle(View v,string id,bool val,Command flip) {
            v.Add(id,Checked(L(id),val),delegate{flip();SaveOptions();}).More(L(id+"Info"));
        }
        string Checked(string name,bool check){return L("checkbox",name,L(check?"on":"off"));}
        View Overlay(View raw) {
            if(overlay=="practice")return Practice();
            if(overlay=="number")return CameraPicker(raw);
            if(overlay=="confirm") {
                var confirmView=new View("confirm",L("confirm"));
                confirmView.Message=ask;
                confirmView.Back=delegate{SetOverlay("");};
                confirmView.Add("cancel",L("cancel"),confirmView.Back);
                confirmView.Add("yes",L("accept"),delegate{Command c=confirm;SetOverlay("");if(c!=null)c();});
                return confirmView;
            }
            if(overlay=="help") {
                raw=helpSource??raw;
                var help=new View("help",L("help",raw.Title));
                help.Back=delegate{SetOverlay("");};
                int i=0;
                string fast=raw.Id=="monitor" || raw.Id.StartsWith("feed.")?"helpFastCamera":"";
                foreach(string k in new[]{raw.Help,raw.ClueKeys?"helpFindClue":"",raw.CameraCaptions?"helpQuickCaption":"",raw.Angle!=""?"helpJoined":"",
                       fast,scene=="MainScene"?"helpLight":"","helpMove","helpTab","helpDetails","helpReview","helpRepeat","helpHud","helpPrompts","helpCues","helpExit"}) {
                    if(string.IsNullOrEmpty(k) || !Words.Has(k))continue;
                    foreach(string part in Words.Lines(L(k)))help.Add((++i).ToString(),part,help.Back);
                }
                return help;
            }
            var v=new View("settings",L("settings"));
            v.Help="helpSettings";
            v.Group=L("speech");
            v.Add("pictures",L("choice",L("pictures"),L("pictures"+options.Pictures)),
                delegate{options.Pictures=(options.Pictures+1)%3;SaveOptions();})
                .Value(delegate(int n){options.Pictures=(options.Pictures+n+3)%3;SaveOptions();}).More(L("picturesInfo"));
            Toggle(v,"hints",options.Hints,delegate{options.Hints=!options.Hints;});
            Toggle(v,"braille",options.Braille,delegate{options.Braille=!options.Braille;});
            Toggle(v,"wholeText",options.Whole,delegate{options.Whole=!options.Whole;});
            v.Read("rate",L("rate",options.Rate)).Value(delegate(int n){options.StepRate(n);SaveOptions();}).More(L("rateInfo"));
            v.Group=L("game");
            Toggle(v,"holdTimer",options.Hold,delegate{options.Hold=!options.Hold;});
            Toggle(v,"alerts",options.Alerts,delegate{options.Alerts=!options.Alerts;});
            Toggle(v,"actions",options.ActionSpeech,delegate{options.ActionSpeech=!options.ActionSpeech;});
            Toggle(v,"joinAngles",options.Angles,delegate{options.Angles=!options.Angles;});
            Toggle(v,"pinnedCamera",options.Pinned,delegate{options.Pinned=!options.Pinned;});
            Toggle(v,"conversation",options.SpeechBubbles,delegate{options.SpeechBubbles=!options.SpeechBubbles;});
            Toggle(v,"showFocus",options.Show,delegate{options.Show=!options.Show;});
            AddCues(v);
            v.Back=delegate{SetOverlay("");};
            v.Add("back",L("back"),v.Back);
            return v;
        }
        GUIStyle ribbon;
        void OnGUI() {
            if(!active || view==null || !options.Show || Event.current.type!=EventType.Repaint || scene=="Video")return;
#if TEST
            long paintStart=Timings.Start();
#endif
            if(ribbon==null) {
                ribbon=new GUIStyle(GUI.skin.box);
                ribbon.normal.textColor=Color.white;
                ribbon.alignment=TextAnchor.MiddleCenter;
                ribbon.wordWrap=true;
                ribbon.richText=false;
            }
            int size=Math.Max(15,Screen.height/48);
            if(ribbon.fontSize!=size)ribbon.fontSize=size;
            string line=Join(view.Title,row==null?"":row.Label);
            float w=Screen.width*.8f;
            float h=Mathf.Min(Screen.height*.21f,ribbon.CalcHeight(new GUIContent(line),w)+10);
            Rect r=new Rect((Screen.width-w)/2,4,w,h);
            var original=GUI.color;
            GUI.color=new Color(.01f,.025f,.039f,.9f);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Box(r,line,ribbon);
            GUI.color=original;
#if TEST
            Timings.Paint(paintStart);
#endif
        }
    }
}
