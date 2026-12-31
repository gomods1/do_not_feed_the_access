using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        // L opens the next flashing cage from any screen. A conversation is
        // over in seconds, so it does not stop at the list of cameras. F2
        // keeps the door, calls, chats and mail.
        string lightGoal="",lastLight="";
        float lightUntil,lightStep;
        void GoToLight() {
            CancelReading();
            if(view==null || scene!="MainScene" || !main.@object || main.@object.menuOpen || !started)return;
            if(overlay=="settings" || overlay=="practice")return;
            if(overlay!="") {
                // As with F2, a list or a question closes without acting.
                overlay=beforeHelp="";
                confirm=null;helpSource=null;
                Scan(true);
            }
            if(Busy()){Say(L("lightBusy"));return;}
            if(RecordingLock()){Say(L("recording"));return;}
            var app=Part<MonitorCamerasController>("MonitorCameras");
            if(!app || !app.isOpen()){Say(L("camerasClosed"));return;}
            bool watching=view.Id.StartsWith("feed.") && openCage!=null;
            string id=null;
            if(liveFeeds!=null)
                id=flashes.Next(liveFeeds.ConvertAll<string>(delegate(Feed f){return f.Id;}),watching?openCage.Id:lastLight,!watching);
            if(id==null){Manual(L("noLights"));return;}
            lightGoal=lastLight=id;
            lightStep=0;
            lightUntil=Time.realtimeSinceStartup+9;
        }
        bool Busy() {
            return view.Choice || view.Back==null || view.Id.StartsWith("talk.") || view.Id.StartsWith("tutorial.") ||
                view.Id=="sendingClip" || view.Id=="summary" || Conversing();
        }
        // One step at a time, through the same controls the player has. The
        // screens on the way are not read.
        void TravelToLight() {
            if(lightGoal=="")return;
            float now=Time.realtimeSinceStartup;
            if(scene!="MainScene" || !main.@object || main.@object.menuOpen || view==null){lightGoal="";return;}
            if(now>lightUntil){EndTravel(L("unavailable"));return;}
            if(now<lightStep || now<refreshAfter || main.@object.isMoving || overlay!="")return;
            if(Busy()){EndTravel("");return;}
            lightStep=now+.3f;
            if(Away) {
                if(view.Id=="room" || view.Id=="fridge")Turn("left");
                else Act(view.Back,false);
                return;
            }
            bool cameras=view.Id=="monitor" || view.Id.StartsWith("feed.");
            var next=view.Find(cameras?lightGoal:"appMonitorCameras");
            if(cameras && next==null) {
                // Already the enlarged one, behind another window until now.
                EndTravel(openCage!=null && openCage.Id==lightGoal?"":L("unavailable"));
                return;
            }
            if(next!=null && next.Disabled){EndTravel(next.Label);return;}
            if(next==null) {
                // Escape on the bare desk opens the pause menu.
                if(view.Id=="desk")EndTravel(L("unavailable"));
                else Act(view.Back,false);
                return;
            }
            if(cameras) {
                positions["monitor"]=lightGoal;
                lightGoal="";
            }
            Act(next.Do,false);
        }
        void EndTravel(string reason) {
            lightGoal="";
            Manual(Join(reason,view.Title));
            if(row!=null)Say(row.Label);
        }
    }
}
