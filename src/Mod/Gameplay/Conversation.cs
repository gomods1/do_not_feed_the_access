using System;
using System.Collections;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        bool wasKnocking,wasRinging;
        int previousDoorNotes;
        float knockEnded=-100;
        int knockRound;
        static bool Ringing {
            get {
                var phone=Part<phoneInterface>("phoneObjectManager");
                return phone && Controls.Field<Hashtable>(phone,"call")!=null;
            }
        }
        void Calls() {
            bool kn=Knock && !Shown("openDoor");
            int notes=DoorNotes;
            bool ring=Ringing;
            // Some visitors start over as soon as they give up. The count
            // of raps falls back without the knocking ever ending.
            var entrance=Part<doorController>("door");
            int round=entrance?Controls.Field<int>(entrance,"knockingCount"):0;
            bool again=round<knockRound;
            knockRound=round;
            if(options.Alerts) {
                bool newNote=notes>previousDoorNotes && !Shown("openDoor");
                if(kn && (!wasKnocking || again))Urgent("knock",L(newNote?"knockAndNote":"knock"));
                else if(newNote)Urgent("doorNote",L("noteArrived"));
                if(ring && !wasRinging)Urgent("ring",L("ring"));
            }
            if(kn)knockEnded=-100;
            else if(wasKnocking && !Shown("openDoor"))knockEnded=Time.realtimeSinceStartup;
            previousDoorNotes=notes;
            wasRinging=ring;wasKnocking=kn;
        }
        void Urgent(string key,string sentence) {
            Record(sentence);
            QueueLine(key,sentence,3,3,0,"");
        }
        static string Portrait() {
            var s=Part<SpriteRenderer>("openDoorImage");
            if(!s || !On(s.gameObject) || !s.enabled || !s.sprite || !s.sprite.texture)return "";
            return s.sprite.texture.name;
        }
        View Conversation() {
            var door=Part<DoorConversationController>("doorConversation");
            var phone=Part<PhoneController>("Phone");
            bool visiting=Shown("openDoor") || (door && door.conversationActive);
            if(!visiting && (!phone || (!phone.conversationActive && !phone.isActive)))return null;
            string image=visiting?Portrait():"";
            string root=visiting?"door":"phone";
            var v=new View("talk."+root,visiting?L("visitor"):L("call"));
            v.Help="helpConversation";
            if(visiting) {
                var number=Part<SpriteRenderer>("openDoorNumber");
                string tag=number && number.enabled && On(number.gameObject) && number.sprite && number.sprite.name=="NumeroPuerta"?L("ad.doorNumber"):"";
                string portrait=Words.Has("guest."+image)?L("guest."+image):"";
                if(portrait!="" || (tag!="" && Shown("openDoor") && (!door || !door.conversationActive)))
                    v.Description=Join(portrait,tag);
                // There may be a short empty landing before a note opens.
                // A visitor with a delayed portrait still has a door event.
                var entrance=Part<doorController>("door");
                if(tag!="" && image=="" && Shown("openDoor") && entrance &&
                   (!door || !door.conversationActive) && Controls.Field<Hashtable>(entrance,"knockEvent")==null) {
                    v.Message=L("noVisitor");
                    v.Help="";
                    return v;
                }
            }
            string state=Controls.Field<string>(visiting?(object)door:phone,"state");
            var other=Get(root+"SoundOther");
            var me=Get(root+"SoundMe");
            // The text fields retain the previous call during the next ring and door animation.
            bool ready=state=="responding" || state=="meResponding" || state=="waitingResponse" || state=="waitResponse" || state=="ending";
            string incoming=ready?TextOf(other):"";
            string outgoing=ready?TextOf(me):"";
            string caller=visiting?L("visitor"):L("caller");
            string calling=visiting?"":Label("phoneSoundCalling");
            if(!ready && visiting)return v;
            bool mine=state=="meResponding";
            // Ending and reply timers keep both old text meshes alive. Keep the last speaker.
            if(!mine && ready && view!=null && view.Id==v.Id &&
               ((outgoing!="" && view.Message==Join(L("me"),outgoing) && view.Find("other")!=null && view.Find("other").Label==Join(caller,incoming)) || view.Message==Join(caller,incoming)))
                v.Message=view.Message;
            else if(mine && outgoing!="")v.Message=Join(L("me"),outgoing);
            else if(!mine && incoming!="")v.Message=Join(caller,incoming);
            else if(calling!="" && !ready)v.Message=calling;
            v.Group=L("replies");
            GameObject buttons=Get(root+"Options");
            int i=0;
            // The game builds the choices starting at the bottom of the speech panel.
            var choices=On(buttons)?buttons.GetComponentsInChildren<phoneOptionClick>():new phoneOptionClick[0];
            Array.Reverse(choices);
            foreach(var opt in choices) {
                string choice=TextOf(opt.gameObject);
                if(choice=="")continue;
                v.Add("reply"+(++i),choice,delegate{
                    if(Controls.Enabled(opt) && choice==TextOf(opt.gameObject))Click(opt);
                    else Say(L("gone"));
                }).At(opt).Lock(!Controls.Enabled(opt) || !Controls.Field<bool>(opt,"clickable"));
            }
            var generic=Part<phoneGenericResponse>(root+"GenericResponse");
            if(i==0 && Controls.Enabled(generic) && TextOf(generic.gameObject)!="") {
                v.Add("reply",TextOf(generic.gameObject),delegate{
                    if(visiting)door.chooseDefault();else phone.chooseDefault();
                }).At(generic);
            }
            if(v.Rows.Count==0 && (state=="responding" || state=="meResponding")) {
                var line=Part<TMPro.TMP_Text>(mine?me:other);
                bool typing=line && line.text!=null && line.maxVisibleCharacters<line.text.Length;
                v.Add("skip",L(typing?"revealLine":"skipLine"),delegate{if(visiting)door.skipText();else phone.skipText();});
            }
            if(v.Rows.Count>0 && v.Rows[0].Id.StartsWith("reply")) {
                var timer=Get(root+"Time");
                var step=visiting?null:Controls.Field<Hashtable>(phone,"currentConversationItem");
                if(timer && (step==null || step["disableTimer"]==null))
                    Decide(v,visiting?(Behaviour)door:phone,timer.transform.localScale.x);
            }
            v.Group=L("clues");
            if(ready)Links(v,other);
            v.Group=L("dialogue");
            if(incoming!="")v.Read("other",Join(caller,incoming)).More(incoming);
            if(outgoing!="")v.Read("self",Join(L("me"),outgoing)).More(outgoing);
            if(!visiting) {
                var end=Part<phoneEndCall>(Child(phone.gameObject,"phoneEndCall"));
                if(Controls.Enabled(end)) {
                    v.Back=delegate{Ask(L("hangup"),delegate{Click(end);});};
                    v.Add("hangup",L("hangup"),v.Back);
                }
            }
            return v;
        }
    }
}
