using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    internal delegate void Command();
    internal delegate void Change(int delta);

    // Keep counting while Help is open. An optional hold freezes the
    // game's own countdown. A menu or another reply starts a new interval.
    internal sealed class ReplyClock {
        int last;
        bool warned;
        float guardUntil;
        // The game can switch from line advancement to a reply between
        // two taps. Guard only the newly auto-focused choice. F2 and
        // deliberate navigation identify the player's intended answer.
        public void AllowSelection() {guardUntil=0;}
        public void Observe(View previous,View current,Row selected,float now) {
            if(current==null || selected==null || selected.Disabled ||
                !(current.Choice || current.Id.StartsWith("talk.") || current.Id.StartsWith("chat.live.")) ||
                !(selected.Id.StartsWith("reply") || selected.Id=="endChat" || (current.Choice && selected.Id.StartsWith("clue.")))) {
                AllowSelection();
                return;
            }
            var old=previous!=null && previous.Id==current.Id?previous.Find(selected.Id):null;
            if(old==null || old.Disabled || !old.SameControl(selected) || old.Label!=selected.Label)
                guardUntil=now+.65f;
        }
        public bool Protect(View current,bool held,float now) {
            return now<guardUntil && (held || !current.Choice || current.Seconds>1);
        }
        public bool Warning(View current,bool held) {
            if(current==null || !current.Choice) {
                last=0;warned=false;
                return false;
            }
            if(current.Seconds>last)warned=false;
            last=current.Seconds;
            if(held || warned || last<1 || last>10)return false;
            warned=true;
            return true;
        }
    }

    internal sealed class Row {
        public readonly string Id;
        public string Label,Group;
        public Command Do;
        public Change Adjust;
        public Behaviour Target;
        object entry;
        public string ClueKey,Word;
        public bool Caption,Collected;
        // Live details change while the player reads them.
        public bool Disabled,Live;
        public readonly List<string> Details=new List<string>();
        internal Row(string id,string label,string group,Command command) {
            Id=id; Label=Words.Clean(label);Group=group;Do=command;
            Details.Add(Label);
        }
        public Row More(params string[] info) {
            foreach(string s in info)foreach(string p in Words.Lines(s))
                if(p!=Label && (Details.Count==1 || Details[Details.Count-1]!=p))Details.Add(p);
            return this;
        }
        public Row Value(Change change){Adjust=change;return this;}
        public Row At(Behaviour target){Target=target;return this;}
        public Row Clue(string key,bool caption,string word=null) {
            ClueKey=key??"";
            Caption=caption;
            Word=word;
            return this;
        }
        public bool SameClue(Row other) {
            return ClueKey!=null && SameControl(other) && other.ClueKey==ClueKey &&
                (Id=="item.time" || Label==other.Label);
        }
        public Row BoundTo(object value){entry=value;return this;}
        internal object Entry {get{return entry;}}
        internal bool SameEntry(Row next) {
            return entry!=null && next!=null && ReferenceEquals(entry,next.entry);
        }
        public bool Represents(object owner,string key) {
            return !string.IsNullOrEmpty(key) && ClueKey==key && ReferenceEquals(entry,owner);
        }
        public bool SameControl(Row next) {
            return next!=null && Id==next.Id && Target==next.Target && ReferenceEquals(entry,next.entry);
        }
        public Row Lock(bool disabled) {
            if(disabled && !Disabled){Label=Words.Get("locked",Label);Details[0]=Label;}
            Disabled=Disabled || disabled;return this;
        }
    }
    internal sealed class View {
        public readonly string Id;
        public string Title,Message="",Reading="",Description="",Group="",Help="",Preferred="";
        public string ChangeText,EntryText;
        string clipState,clipCaption;
        // Keep the last spoken subtitle through the confirmation. The
        // video may continue behind it and produce a different line.
        public void ClipPrompt(View previous) {
            if(previous!=null)clipCaption=previous.clipCaption;
        }
        public void ClipStatus(View previous,string state,string caption,bool hasReply=false) {
            clipState=state;
            clipCaption=caption;
            if(previous!=null && previous.Id.StartsWith("diary."))Preferred="play";
            if(hasReply && previous!=null && previous.Id=="sendingClip")Preferred="reply";
            if(previous!=null && previous.Id!=Id && caption!="" && caption==previous.clipCaption &&
               (previous.Id=="sendClip" || previous.Id=="sendingClip"))EntryText=state;
            if(previous==null || previous.Id!=Id || previous.clipState==null)return;
            if(state==previous.clipState)ChangeText=caption;
            else if(caption==previous.clipCaption || caption=="")ChangeText=state;
        }
        public readonly List<ActionCue> Motion=new List<ActionCue>();
        // What the thumbnail panel shows beside this view.
        public View Pinned;
        public string Movement="",DisplayText="";
        // Both angles of a cage in one view. Angle is the enlarged one, the
        // only one the camera tools act on. Scenes has a picture for each and
        // Places the prefix of its movements with the name of the place.
        public string Angle="";
        public string[] Scenes;
        public readonly List<string[]> Places=new List<string[]>();
        public string PlaceOf(string action) {
            foreach(var p in Places)if(action.StartsWith(p[0],StringComparison.Ordinal))return p[1];
            return "";
        }
        // Only the picture that changed, not the other one again.
        public string ArtSince(View old) {
            if(Scenes==null || old==null || old.Scenes==null || old.Scenes.Length!=Scenes.Length)return Description;
            string text="";
            for(int i=0;i<Scenes.Length;i++)
                if(Scenes[i]!=old.Scenes[i] && Scenes[i]!="")text+=(text==""?"":" ")+Scenes[i];
            return text;
        }
        public readonly List<Row> Rows=new List<Row>();
        public readonly List<string> Content=new List<string>();
        public Command Back;
        public bool Choice;
        public bool ClueKeys,Tuning,CanNameGroups;
        public bool CameraCaptions {get{return Id.StartsWith("feed.") || Id.StartsWith("clip.");}}
        public int AppRows=-1;
        public int InboxSize,InboxOffset;
        public int Seconds;
        public string Urgent="";
        public View(string id,string title) {Id=id;Title=title;}
        public bool SameContent(View other) {
            return other!=null && Id==other.Id && Title==other.Title && Message==other.Message &&
                   Reading==other.Reading && Description==other.Description && Choice==other.Choice;
        }
        public bool PromptChanged(View previous) {
            if(previous==null || Id!=previous.Id)return true;
            if(Choice!=previous.Choice)return true;
            if(!Choice && !Id.StartsWith("talk.") && !Id.StartsWith("chat.live."))return false;
            if(Message!=previous.Message || Urgent!=previous.Urgent)return true;
            if(Choice)foreach(var old in previous.Rows) {
                if(!old.Id.StartsWith("reply"))continue;
                var now=Find(old.Id);
                if(now==null || now.Label!=old.Label || now.Target!=old.Target)return true;
            }
            return false;
        }
        public Row Add(string id,string label,Command action) {
            var r=new Row(id,label,Group,action);
            if(r.Label!="")Rows.Add(r);
            return r;
        }
        public Row Read(string id,string label){return Add(id,label,null);}
        public Row Find(string id){return Rows.Find(delegate(Row r){return r.Id==id;});}
        public Row OnReturn(string id) {
            var saved=Find(id);
            // A window-switching control belongs to the shell. Returning
            // to the app should land inside its content.
            if(AppRows>0 && saved!=null && Rows.IndexOf(saved)>=AppRows)return Rows[0];
            return saved;
        }
        public Row FollowMail(Row old,Row candidate,int oldIndex) {
            if(Id!="inbox" || old==null || old.Entry==null || !old.Id.StartsWith("mail"))return candidate;
            if(old.SameEntry(candidate))return candidate;
            foreach(var r in Rows)if(r.Id.StartsWith("mail") && old.SameEntry(r))return r;
            // A deadline or a page change can remove the message altogether.
            // Do not turn a repeat press into opening its replacement.
            int slot=Math.Min(Rows.Count,Math.Max(0,oldIndex));
            var gap=new Row("mailMissing",Words.Get("mailGone"),Words.Get("inbox"),null).BoundTo(old.Entry);
            Rows.Insert(slot,gap);
            if(AppRows>=slot)AppRows++;
            return gap;
        }
        // Native collection belongs to a story, even on a page that
        // includes several of them. A second spelling is the same action.
        public bool OffersClue(object owner,string key) {
            foreach(var r in Rows)if(r.Represents(owner,key))return true;
            return false;
        }
        public Row NextClue(Row focused,bool captionOnly) {
            int current=captionOnly || focused==null || focused.Id=="missingClue"?-1:Rows.IndexOf(focused);
            for(int i=1;i<=Rows.Count;i++) {
                var next=Rows[(current+i)%Rows.Count];
                if(next.ClueKey!=null && next.Do!=null && !next.Disabled && (!captionOnly || next.Caption))return next;
            }
            return null;
        }
        // A disappearing clue must not silently turn into another action.
        // Keep a read-only explanation at the previous cursor until the
        // player navigates. It holds no game object or activation callback.
        public Row MissingClue(int index,string reason) {
            var old=Find("missingClue");
            if(old!=null) {
                old.Label=old.Details[0]=Words.Clean(reason);
                return old;
            }
            index=Math.Min(Rows.Count,Math.Max(1,index));
            var gap=new Row("missingClue",reason,Words.Get("clues"),null);
            Rows.Insert(index,gap);
            if(AppRows>=index)AppRows++;
            return gap;
        }
        public Row PreserveClue(Row old,int index,Row candidate) {
            if(old==null)return candidate;
            if(old.Collected && old.ClueKey!=null && candidate==null) {
                // Finishing a note is not a request to answer or hang up.
                // Continue in the same clue group, then wait for F2 or
                // explicit navigation away from the notice.
                for(int d=0;d<Rows.Count;d++) {
                    var r=Rows[(Math.Max(0,index)+d)%Rows.Count];
                    if(r.ClueKey!=null && r.Do!=null && !r.Disabled && r.Group==old.Group)return r;
                }
                if(Choice && !string.IsNullOrEmpty(Urgent))return MissingClue(index,Words.Get("cluesDone"));
                foreach(var r in Rows)
                    if(r.Id.StartsWith("reply") || r.Id=="endChat")return MissingClue(index,Words.Get("noClueHere"));
                return null;
            }
            if(old.Id=="missingClue") {
                // R and Enter must stay accurate as a new subtitle appears
                // and disappears. The notice itself never becomes a button.
                string available=Words.Get("clueAvailable");
                string tuning=Words.Get("ad.tuning");
                string reason=Tuning?tuning:NextClue(null,false)!=null?available:
                    old.Label==available || old.Label==tuning?Words.Get("noClueHere"):old.Label;
                return MissingClue(index,reason);
            }
            if(old.ClueKey==null || old.SameClue(candidate))return candidate;
            return MissingClue(index,Words.Get("expiredClue",old.Label));
        }
        public Row NextNotice(Row focused,bool ringing,bool atDoor) {
            var choices=new List<Row>();
            if(ringing && Find("answer")!=null)choices.Add(Find("answer"));
            foreach(var r in Rows)if(r.Id.StartsWith("open.chat"))choices.Add(r);
            if(atDoor) {
                var door=Find("door")??Find("turn");
                if(door!=null)choices.Add(door);
            }
            if(CanNameGroups && !Choice)
                foreach(var r in Rows)if(r.Id.StartsWith("circle."))choices.Add(r);
            foreach(var r in Rows)if(r.Id.StartsWith("open.email"))choices.Add(r);
            choices.RemoveAll(delegate(Row r){return r.Disabled;});
            if(choices.Count==0)return null;
            return choices[(choices.IndexOf(focused)+1)%choices.Count];
        }
        public void Note(string s) {Content.AddRange(Words.Lines(s));}
    }
}
