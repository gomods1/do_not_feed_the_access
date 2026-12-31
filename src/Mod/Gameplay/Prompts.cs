using System;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        internal bool HoldChoices {get{return options.Hold;}}
        void Decide(View v,Behaviour prompt,float seconds) {
            v.Choice=true;
            v.Message=Join(v.Message,options.Hold?L("frozenReply"):L("timedReply"));
            var r=v.Rows.Find(delegate(Row x){return !x.Disabled;});
            if(r!=null) {
                v.Preferred=r.Id;
                v.Urgent=r.Id;
            }
            v.Seconds=Mathf.CeilToInt(Mathf.Max(0,seconds));
        }
        bool PromptKey(string key) {
            if(key=="hold") {
                options.Hold=!options.Hold;
                SaveOptions();
                Say(Checked(L("holdTimer"),options.Hold));
                return true;
            }
            if(key!="prompt")return false;
            if(view.Urgent!="") {
                var r=view.Find(view.Urgent);
                if(r!=null) {
                    replyClock.AllowSelection();
                    if(view.Choice)Say(options.Hold?L("frozenReply"):L("seconds",view.Seconds));
                    Focus(r,true);return true;
                }
            }
            if(view.Id=="tiles" && WaitingAlert()!="") {
                // The arrows play here. The game's menu lists the alerts.
                request=Ringing?"answer":DoorWaiting?"turn":"";
                foreach(var n in Notices())if(n.type=="chat" && !Ringing)request="open.chat"+n.position;
                boardMenu=true;nextScan=0;
                return true;
            }
            var notice=view.NextNotice(row,Ringing,DoorWaiting);
            if(notice!=null){Focus(notice,true);return true;}
            // Say what is waiting when the game does not let the player leave,
            // and tell a visitor who gave up from nothing at all.
            string alert=WaitingAlert();
            if(alert!="")Say(Join(alert,L("alertBusy")));
            else Say(L(Time.realtimeSinceStartup-knockEnded<30f?"noVisitor":"noNotices"));
            return true;
        }
    }
}
