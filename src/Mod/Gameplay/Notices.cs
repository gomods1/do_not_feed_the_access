using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        readonly Dictionary<int,string> notices=new Dictionary<int,string>();
        static notificationInterface[] Notices() {
            var g=Get("desktopNotification");
            return On(g)?g.GetComponentsInChildren<notificationInterface>():new notificationInterface[0];
        }
        static string NoticeName(notificationInterface n) {
            if(n.type=="email") {
                // The native badge is hidden for a single unread message.
                string count=Label(n.gameObject,"desktopNotificationEntryNumber");
                if(count=="") {
                    var mail=Part<EmailController>("Email");
                    int unread=mail?mail.getUnread():0;
                    if(unread>0)count=unread.ToString();
                }
                return Join(L("notifyMail"),count==""?"":L("unread",count));
            }
            return Join(L("notifyChat"),Illustration("image",Child(n.gameObject,"desktopNotificationEntryImage")));
        }
        static bool Away {get{return main.@object.getDirection()=="right";}}
        static bool DoorWaiting {get{return !Shown("openDoor") && (Knock || DoorNotes>0);}}
        // Knocks, calls and chats are announced on every screen. These are
        // the ones still waiting, wherever the player is.
        static string WaitingAlert() {
            string all=Ringing?L("ring"):"";
            foreach(var n in Notices())if(n.type=="chat")all=Join(all,L("notifyChat"));
            return Join(all,DoorWaiting?DoorName():"");
        }
        bool AlertWaiting() {
            return scene=="MainScene" && main.@object && !main.@object.menuOpen && started && WaitingAlert()!="";
        }
        // The game keeps the player in place during a chat or a call.
        static bool Conversing() {
            var chat=Part<ChatController>("Chat");
            var phone=Part<PhoneController>("Phone");
            return (chat && chat.actives>0) || (phone && phone.isActive);
        }
        // Give F2 a control for every announced alert on screens that do not
        // list it themselves. Enter goes there. It never answers or opens it.
        View Alerted(View v) {
            // Without controls of its own, as on the 2048 board, a screen
            // would focus the alert by itself and give it the next Enter.
            if(v==null || v.Choice || v.Back==null || v.Rows.Count==0 || v.Id=="sendingClip" || Conversing())return v;
            bool away=Away;
            v.Group=L("notices");
            if(Ringing && v.Find("answer")==null) {
                if(away)v.Add("answer",Join(L("turnDesk"),L("ring")),delegate{ReturnTo(v,"answer");});
                else Button(v,Part<phoneInterface>("phoneObjectManager"),"answer",L("answer"));
            }
            if(v.Rows.Find(delegate(Row r){return r.Id.StartsWith("open.chat");})==null)foreach(var n in Notices()) {
                if(n.type!="chat")continue;
                string id="open.chat"+n.position;
                if(away)v.Add(id,Join(L("turnDesk"),NoticeName(n)),delegate{ReturnTo(v,id);});
                else v.Add(id,Join(L("openNotice"),NoticeName(n)),delegate{v.Back();request=id;});
            }
            if(!DoorWaiting)return v;
            if(away) {
                if(v.Id!="room" && v.Find("door")==null)v.Add("door",DoorName(),v.Back);
            } else if(v.Find("turn")==null && CanTurn())v.Add("turn",Join(L("turnRoom"),DoorName()),delegate{
                // The game does not turn away from an open mail reply.
                if(v.Id=="replyMail")v.Back();
                Turn("right");
            });
            return v;
        }
        void ReturnTo(View v,string target) {
            // Turning closes the fridge by itself. Other popups block it.
            if(v.Id!="room" && v.Id!="fridge")v.Back();
            Turn("left");
            request=target;
        }
        void DetectNotifications() {
            var stories=Get("storyNotificationesContainer");
            if(On(stories))foreach(var alert in stories.GetComponentsInChildren<storyStatusChangeIntarface>()) {
                // The game keeps spent notices and can create several
                // before it is ready to show the first one.
                if(!alert.enabled || Controls.Field<string>(alert,"status")!="2")continue;
                int key=alert.GetInstanceID();
                if(notices.ContainsKey(key))continue;
                var label=Part<TMPro.TMP_Text>(Child(alert.gameObject,"tplStoryStatusChangeText"));
                if(!label || label.fontSize<=0 || !TextVisible(label,null))continue;
                string line=TextOf(label.gameObject);
                if(line=="")continue;
                notices[key]=line;
                Record(line);
                RememberStory(line);
                if(options.Alerts)QueueLine("stamp."+key,line,2,14,.1f,"");
            }
            bool away=Away;
            foreach(var n in Notices()) {
                // Mail waits at the desk. A chat gives up within seconds.
                if(n.type!="chat" && (n.type!="email" || away))continue;
                int id=n.GetInstanceID();
                string label=NoticeName(n);
                if(notices.ContainsKey(id) && (n.type=="chat" || notices[id]==label))continue;
                if(notices.Count>200)notices.Clear();
                notices[id]=label;
                if(options.Alerts)Urgent("notice."+n.type,label);
            }
        }
        void Notifications(View v) {
            if(Away)return;
            v.Group=L("notices");
            foreach(var n in Notices()) {
                if(n.type!="email" && n.type!="chat")continue;
                string msg=NoticeName(n);
                string id=n.type+n.position;
                var button=Part<notificationButtonInterface>(Child(n.gameObject,"desktopNotificationEntryAccept"));
                bool email=n.type=="email";
                if(button && On(button.gameObject))v.Add("open."+id,Join(L("openNotice"),msg),delegate{
                    Click(button);
                    if(email)request="firstUnread";
                }).At(button).Lock(!Controls.Enabled(button));
                Button(v,Part<notificationButtonInterface>(Child(n.gameObject,"desktopNotificationEntryCancel")),"dismiss."+id,Join(L("hideNotice"),msg));
            }
        }
    }
}
