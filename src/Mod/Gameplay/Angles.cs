using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        // Six cages sell a second angle. Both render while the cage is open
        // and share a notebook page, but the game only draws speech bubbles
        // over the enlarged one. Read both as one cage and enlarge the angle
        // where somebody speaks. Off in the settings, each angle is a camera.
        readonly Follow follow=new Follow();
        Feed openCage;
        string tunedCage="",shownAngle="";
        static Camera CameraOf(Feed f) {
            var c=f.Scene?f.Scene.GetComponent<storyCameraInterface>():null;
            return c?c.cameraObject:null;
        }
        List<Feed> Cages(List<Feed> all) {
            if(!options.Angles)return all;
            var list=new List<Feed>();
            foreach(var f in all) {
                var first=list.Find(delegate(Feed x){return x.Story==f.Story;});
                if(first==null)list.Add(f);
                else {first.Other=f;f.Other=first;}
                // The same row before and after the second angle is bought.
                f.Id="camera"+f.Index;
            }
            return list;
        }
        static bool Enlarged(Feed f) {
            return main.selectedCamera && (main.selectedCamera==f.Scene || (f.Other!=null && main.selectedCamera==f.Other.Scene));
        }
        static bool Flashing(Feed f) {
            if(f.Waiting || f.Lost || !f.Scene)return false;
            foreach(var script in f.Scripts)if(script.action)return true;
            return false;
        }
        // A line stays among the running steps for as long as it is shown.
        static bool Speaking(Feed f) {return Line(f)!="";}
        static string Line(Feed f) {
            if(f.Waiting || f.Lost || !f.Scene)return "";
            foreach(var script in f.Scripts) {
                var step=script.getCurrentEvents() as Hashtable;
                if(step==null)continue;
                if(Says(step))return step["text"]+" ";
                var several=step["actions"] as UnityScript.Lang.Array;
                if(several!=null)foreach(object s in several)if(Says(s as Hashtable))return ((Hashtable)s)["text"]+" ";
            }
            return "";
        }
        static bool Says(Hashtable step) {return step!=null && (step["action"] as string)=="say";}
        // Open a cage on the conversation, or on the angle with its lamp lit.
        static Feed Lead(Feed f) {
            if(f.Other==null || Speaking(f))return f;
            return Speaking(f.Other) || (Flashing(f.Other) && !Flashing(f))?f.Other:f;
        }
        // The lamp closes the other angle first, with its lighting. The game
        // drops night vision on the way, so put it back.
        bool ShowAngle(Feed to) {
            var night=Part<nightCameraBtn>("MonitorRightMenuNight");
            bool green=night && night.nightModeEnabled();
            if(to==null || !to.Cell || !Controls.Click(to.Cell.led,0) || main.selectedCamera!=to.Scene)return false;
            if(green) {
                night.GetComponent<monkeyAppButtonInterface>().setPush();
                night.setNightMode();
            }
            nextScan=0;
            return true;
        }
        void ChooseAngle(Feed to) {
            if(ShowAngle(to))follow.Hold(Time.realtimeSinceStartup);
            else Say(L("unavailable"));
        }
        void FollowSpeech() {
            var f=openCage;
            // Help keeps the camera behind it. A question must not change.
            var cage=overlay==""?view:overlay=="confirm"?null:covered;
            if(f==null || f.Other==null || cage==null || cage.Id!=f.ViewId || scene!="MainScene" || !main.@object ||
               main.@object.menuOpen || main.@object.isMoving || !Enlarged(f)) {
                follow.Reset();
                return;
            }
            float now=Time.realtimeSinceStartup;
            var here=main.selectedCamera==f.Scene?f:f.Other;
            if(!follow.Turn(Line(here),Line(here.Other),now))return;
            var safety=Part<safetyNetController>("safetyNet");
            var chat=Part<ChatController>("Chat");
            if(RecordingLock() || Shown("recItems") || main.@object.tutorialMode || Time.timeScale<=0 || (chat && chat.actives>0) ||
               (safety && (safety.status() as string)=="enabled"))return;
            // About to record this angle.
            if(overlay=="" && row!=null && row.Id=="record" && now-lastKey<10)return;
            bool done=ShowAngle(here.Other);
#if TEST
            Log.Info("Follow "+here.Other.Key+" "+done);
#endif
        }
    }
}
