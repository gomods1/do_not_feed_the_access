using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        void ClearLamps() {
            liveFeeds=null;
            signals.Clear();
            flashes.Clear();
            lampNames.Clear();
            waiting.RemoveAll(delegate(Pending p){return p.Key.StartsWith("signal");});
        }
        // The game plays its flash sound in every window and in the room
        // for as long as the camera application is open and the player is
        // awake at home. Name the cage under the same conditions.
        float lampScan;
        void ObserveLamps() {
            var game=scene=="MainScene"?main.@object:null;
            if(!game || !started || !main.winManager || main.endingGame){ClearLamps();return;}
            if(game.menuOpen || game.isMoving)return;
            var app=Part<MonitorCamerasController>("MonitorCameras");
            if(!app || !app.isOpen() || game.endingDay || !game.playerAvailable()){ClearLamps();return;}
            float now=Time.realtimeSinceStartup;
            bool watching=view!=null && (view.Id=="monitor" || view.Id.StartsWith("feed."));
            if(liveFeeds==null || now>=lampScan) {
                lampScan=now+1;
                liveFeeds=Cages(Grid());
            }
            bool fresh=false;
            foreach(Feed feed in liveFeeds) {
                bool lit=Flashing(feed) || (feed.Other!=null && Flashing(feed.Other));
                bool told=watching && Enlarged(feed);
                lampNames[feed.Id]=feed.Name;
                if(flashes.Update(feed.Id,lit,told,now) && options.Alerts) {
                    fresh=true;
#if TEST
                    Log.Info("Lamp "+feed.Id+" frame "+Time.frameCount);
#endif
                    Record(L("flashing",feed.Name));
                }
                signals.Observe(feed.Id,lit,!told,now);
            }
            if(fresh && options.LedStyle>0) {
                SayFlashes();
                if(options.Hints && hinted.Add("light"))QueueLine("lightHint",L("helpLight"),2,20,.3f,"");
            }
            // The mod's own cue is a place on the panel. Elsewhere the
            // game's sound is enough.
            if(!watching || overlay!="" || !options.Alerts){signals.StopSounds();return;}
            if(Cues.Cooling(0,now))return;
            string key=signals.Take();
            if(key==null)return;
            foreach(Feed f in liveFeeds) {
                if(f.Id!=key || !f.Cell || !f.Scene || Enlarged(f))continue;
#if TEST
                Log.Info("Relay "+f.Id+" frame "+Time.frameCount);
#endif
                bool other=f.Other!=null && !Flashing(f);
                if(!LampSound(other?f.Other:f) && options.LedStyle==0)QueueLine("signal."+f.Id,f.Name,3,8,0f,view.Id);
                break;
            }
        }
        // The small, movable LED panel is its own frame of reference. Empty
        // sockets also count when normalizing a partly filled grid.
        bool LampSound(Feed f) {
            var lamp=f.Cell.led;
            if(!lamp || !lamp.transform.parent)return Sound(0,.5f,.5f);
            var p=lamp.transform.localPosition;
            float left=p.x,right=p.x,bottom=p.y,top=p.y;
            foreach(Transform t in lamp.transform.parent) {
                if(!t.gameObject.activeInHierarchy || !t.GetComponent<ledInterface>())continue;
                var cell=t.localPosition;
                left=Mathf.Min(left,cell.x);right=Mathf.Max(right,cell.x);
                bottom=Mathf.Min(bottom,cell.y);top=Mathf.Max(top,cell.y);
            }
            float x=right>left?.08f+.84f*(p.x-left)/(right-left):.5f;
            float y=top>bottom?(p.y-bottom)/(top-bottom):.5f;
            return Sound(0,x,y);
        }
        static Vector2 ScreenPoint(Transform t) {
            var camera=Part<Camera>("MainCamera");
            if(camera && t) {
                var p=camera.WorldToViewportPoint(t.position);
                if(p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1)return new Vector2(p.x,p.y);
            }
            return new Vector2(.5f,.5f);
        }
        void CueClues(View before,View now,bool change) {
            if(overlay!="" || scene!="MainScene" ||
                !(now.CameraCaptions || now.Id.StartsWith("talk.") || now.Id.StartsWith("chat.live.")))return;
            Row first=null;
            var words=new List<string>();
            float time=Time.realtimeSinceStartup;
            foreach(var r in now.Rows) {
                if(r.Disabled || !r.Target || r.ClueKey==null)continue;
                if((change || before.Tuning) && r.Id.StartsWith("item."))continue;
                Row old=change?null:before.Find(r.Id);
                if(old!=null && (r.Id=="item.time" || old.Label==r.Label))continue;
                if(chorus && r.Caption && now.Id.StartsWith("feed."))continue;
                if(first==null)first=r;
                if(!now.CameraCaptions || string.IsNullOrEmpty(r.Word))continue;
                // A thing in a moving picture comes and goes. A word in a
                // subtitle can only be taken while the line lasts.
                float at;
                string key="clue."+now.Id+"."+r.ClueKey;
                if(!r.Caption && spokenAt.TryGetValue(key,out at) && time-at<45)continue;
                spokenAt[key]=time;
                words.Add(r.Word);
            }
            if(first==null)return;
            var p=ScreenPoint(first.Target.transform);
            var feed=main.selectedCamera?first.Target.GetComponentInParent<storyCameraInterface>():null;
            if(feed && feed.cameraObject) {
                var pos=feed.cameraObject.WorldToViewportPoint(first.Target.transform.position);
                p=new Vector2(pos.x,pos.y);
            }
            Sound(1,p.x,p.y);
            SayClues(words,now.Id);
        }
        readonly int[] severity={-1,-1,-1};
        static readonly string[] gauges={"health","food","rest"};
        static readonly string[] holders={"healthContainer","hungerContainer","sleepContainer"};
        static int ConditionIndex(int id) {
            if(id==0) {
                var health=Part<HealthController>(holders[0]);
                string val=Controls.Field<string>(health,"healthStatus");
                return val=="critical"?3:val=="bad"?2:val=="regular"?1:0;
            }
            if(id==1) {
                var food=Part<HungerController>(holders[1]);
                string val=Controls.Field<string>(food,"hungerMode");
                return val=="starving"?3:val=="dangerouslyHungry"?2:val=="veryHungry"?1:0;
            }
            var rest=Part<SleepController>(holders[2]);
            string penalty=Controls.Field<string>(rest,"penalty");
            return penalty=="exhausted"?3:penalty=="veryTired"?2:penalty=="tired"?1:0;
        }
        static int Amount(int id) {
            return Mathf.RoundToInt(id==0?HealthController.health:id==1?HungerController.hunger:SleepController.sleep);
        }
        void CheckConditions() {
            int urgent=-1;
            for(int i=0;i<severity.Length;i++) {
                int previous=severity[i],current=ConditionIndex(i);
                if(previous==current)continue;
                severity[i]=current;
                var channel="need."+gauges[i];
                waiting.RemoveAll(delegate(Pending p){return p.Key==channel;});
                if(!options.Alerts || current==0 || current<previous || (previous<0 && current<2))continue;
                string msg=L(channel+current,Amount(i));
                Record(msg);
                QueueLine(channel,msg,current==3?3:2,10,.18f,"");
                if(urgent<0 || current>severity[urgent])urgent=i;
            }
            if(urgent>=0) {
                var holder=Get(holders[urgent]);
                var p=ScreenPoint(holder?holder.transform:null);
                Sound(2,p.x,p.y);
            }
        }
    }
}
