using System;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        int position;
        float Level(int family) {return options.Volume*options.Mix[family]*.01f;}
        bool Sound(int family,float x,float y) {
            return overlay=="" && Cues.Play(family,x,y,Level(family),Time.realtimeSinceStartup,false);
        }
        void AddVolume(View v,int family) {
            string key=family<0?"cueVolume":"volume."+Cues.Names[family];
            int value=family<0?options.Volume:options.Mix[family];
            v.Read(key,L("cuePercent",L(key),value*10)).Value(delegate(int delta){
                int n=Mathf.Clamp(value+delta,0,10);
                if(family<0)options.Volume=n;else options.Mix[family]=n;
                if(value==n)Say(L("cuePercent",L(key),n*10));
                else if(n==0){signals.StopSounds();Cues.Clear();}
                else if(family>=0 && Level(family)>0)Sample(family);
                SaveOptions();
            }).More(L("volumeInfo"));
        }
        void AddCues(View v) {
            v.Group=L("sounds");
            v.Add("practice",L("practice"),delegate{SetOverlay("practice");}).More(L("practiceHelp"));
            AddVolume(v,-1);
            for(int i=0;i<Cues.Names.Length;i++)AddVolume(v,i);
            v.Add("ledStyle",L("choice",L("ledStyle"),L("style"+options.LedStyle)),delegate{Style(1);})
                .Value(Style).More(L("styleInfo"));
        }
        void Style(int step) {
            options.LedStyle=(options.LedStyle+3+step)%3;SaveOptions();
        }
        void Sample(int id) {
            if(Level(id)<=0){Say(L("cueOff"));return;}
            if(!Cues.Ready){Say(L("cueError"));return;}
            float x=position==1?.04f:position==2?.96f:.5f;
            float y=position==3?1:position==4?0:.5f;
            Cues.Play(id,x,y,Level(id),Time.realtimeSinceStartup,true);
        }
        View Practice() {
            var v=new View("practice",L("practice"));
            v.Help="practiceHelp";
            v.Message=L("practiceHint");
            for(int i=0;i<Cues.Names.Length;i++) {
                int id=i;
                string family=Cues.Names[id];
                v.Add(family,L("choice",L("volume."+family),L("cuePosition"+position)),delegate{Sample(id);})
                    .Value(delegate(int d){position=(position+5+d)%5;}).More(L("explain."+family),L("cueMap"));
            }
            v.Back=delegate{SetOverlay("settings");};
            v.Add("back",L("back"),v.Back);
            return v;
        }
    }
}
