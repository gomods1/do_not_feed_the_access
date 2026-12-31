using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        sealed class Pending {
            internal string Text, Key, Owner, Place="";
            internal int Priority;
            internal float Expires,After;
        }
        readonly List<Pending> waiting=new List<Pending>();
        readonly Dictionary<string,float> spokenAt=new Dictionary<string,float>();
        float quietUntil;
        // The place named last in a view with two angles.
        string heardPlace="";
        // A key press silences the reader and would take an alert with it.
        float lastKey=-10;
        readonly Flashes flashes=new Flashes();
        readonly Dictionary<string,string> lampNames=new Dictionary<string,string>();
        readonly Queue<string> reading=new Queue<string>();
        string readingOwner="";
        // A held arrow can traverse five controls per second. Keep focus
        // and review current on every step, without filling Prism's queue.
        Row echo;
        string echoOwner="",echoGroup="";
        float echoAt,lastMove=-1;
        void ClearEcho() {
            echo=null;
            lastMove=-1;
        }
        void MoveEcho(string group,bool number) {
            if(view==null || row==null)return;
            float now=Time.realtimeSinceStartup;
            bool rapid=now-lastMove<.25f;
            lastMove=now;
            echo=row;
            echoOwner=view.Id;
            echoGroup=group;
            echoAt=now+(number?.48f:rapid?.25f:0);
            quietUntil=Math.Max(quietUntil,echoAt);
            FlushEcho(now);
        }
        void FlushEcho(float now) {
            if(echo==null || now<echoAt)return;
            var target=echo;
            echo=null;
            if(view==null || view.Id!=echoOwner || !target.SameControl(row))return;
            if(echoGroup!="")Say(echoGroup);
            Say(row.Label);
            quietUntil=Math.Max(quietUntil,now+Duration(row.Label)+(echoGroup==""?0:Duration(echoGroup)));
        }
        void CancelReading() {
            reading.Clear();
            readingOwner="";
        }
        void Manual(string text) {
            ClearEcho();
            Say(text);
            quietUntil=Math.Max(quietUntil,Time.realtimeSinceStartup+Duration(text));
        }
        void ReviewLine(string text) {
            // Review takes over the picture. Keep unseen events, including
            // a single-frame card. A reviewed action needn't play twice.
            if(view!=null && (current==page || (current==focus && row!=null &&
                    (row.Id=="scene" || row.Id=="motion")))) {
                waiting.RemoveAll(delegate(Pending p) {
                    if(p.Owner!=view.Id)return false;
                    if(p.Key=="scene")return true;
                    if(!p.Key.StartsWith("action.") && p.Key!="card")return false;
                    if(p.Text!=text && Array.IndexOf(Words.Lines(p.Text),text)<0)return false;
                    spokenAt[p.Key]=Time.realtimeSinceStartup;
                    return true;
                });
            }
            Manual(text);
        }
        void ReadPage(string text,bool automatic) {
            CancelReading();
            if(view==null || string.IsNullOrEmpty(text))return;
            waiting.RemoveAll(delegate(Pending p){return p.Key=="scene" && !automatic;});
            readingOwner=view.Id;
            if(Words.Whole)reading.Enqueue(Words.Flow(text));
            else foreach(string phrase in Words.Phrases(text,Words.Language=="ch"?30:78))reading.Enqueue(phrase);
            if(!automatic)quietUntil=Time.realtimeSinceStartup;
        }
        void DocumentChanged(string before,string after,bool entering) {
            CancelReading();
            if(string.IsNullOrEmpty(after))return;
            // Ticking the agreement reveals one new clause. Read that
            // change immediately, without re-sending the rest of page four.
            if(!entering && !string.IsNullOrEmpty(before)) {
                if(before.StartsWith(after,StringComparison.Ordinal))return;
                if(after.StartsWith(before,StringComparison.Ordinal)) {
                    string added=after.Substring(before.Length).TrimStart(' ','\r','\n','.','。','*');
                    if(added!="") {
                        Announce(added);
                        RememberStory(added);
                        quietUntil=Math.Max(quietUntil,Time.realtimeSinceStartup+Duration(added));
                    }
                    return;
                }
            }
            Record(after);
            RememberStory(after);
            ReadPage(after,true);
        }
        void QueueLine(string key,string text,int priority,float ttl,float delay,string owner,string place="") {
            text=Clean(text);
            if(text=="")return;
            waiting.RemoveAll(delegate(Pending p){return p.Key==key;});
            float now=Time.realtimeSinceStartup;
            waiting.Add(new Pending{Key=key,Text=text,Priority=priority,Expires=now+ttl,After=now+delay,Owner=owner,Place=place});
        }
        // The game can change a focused control and the corresponding
        // status message in the same scan. Keep both in review, but use
        // one spoken update. Explicit navigation and R are unaffected.
        bool FocusUpdate(View screen,Row next,bool sameRecord) {
            if(next==null)return true;
            if(screen.Id=="room" && next.Id=="door")
                waiting.RemoveAll(delegate(Pending p){return p.Key=="knock" || p.Key=="doorNote";});
            if(sameRecord && screen.Id.StartsWith("feed.") && screen.Find("notice")!=null)
                foreach(var p in waiting)if(p.Owner==screen.Id && p.Key=="notice")return false;
            return true;
        }
        // A circle is drawn in a second pass after the page and its
        // keywords appear. Never move a reader off the current clue.
        void NewCircles(View previous,View now,Row selected) {
            if(!now.CanNameGroups || previous==null || now.Id!=previous.Id || now.Choice)return;
            foreach(var r in now.Rows) {
                if(!r.Id.StartsWith("circle.") || r.Disabled || r==selected)continue;
                var prior=previous.Find(r.Id);
                if(prior!=null && !prior.Disabled)continue;
                string text=L("newCircle",r.Label);
                Record(text);
                if(options.Alerts)QueueLine(r.Id,text,2,12,.2f,now.Id);
            }
        }
        // The pinned picture gives way to everything else. Pinning a cage
        // describes it like opening it, with the same texts and the same
        // guard against repeats. Afterwards only changes are read. Each line
        // starts with the cage number.
        string describedPin="";
        void PinnedEvents(View before,View now) {
            var side=now.Pinned;
            var old=before==null?null:before.Pinned;
            bool quiet=side==null || side.Tuning || !options.Pinned;
            bool same=!quiet && old!=null && old.Id==side.Id && !old.Tuning;
            waiting.RemoveAll(delegate(Pending p) {
                return p.Key.StartsWith("pin.") && (!same ||
                    (p.Key.StartsWith("pin.action.") && !HasAction(side,p.Key.Substring(4))));
            });
            if(side==null && (now.Id=="monitor" || now.Id.StartsWith("feed.")))describedPin="";
            if(quiet)return;
            float at,time=Time.realtimeSinceStartup;
            bool entry=side.Id!=describedPin;
            describedPin=side.Id;
            if(options.Pictures!=0 && (entry || (same && side.Description!=old.Description))) {
                // Same guard as the enlarged picture of this camera.
                string seen=entry?side.Description:side.ArtSince(old),art=side.Id+"."+seen.GetHashCode();
                waiting.RemoveAll(delegate(Pending p){return p.Key=="pin.scene";});
                if(seen!="" && (!spokenAt.TryGetValue(art,out at) || (options.Pictures>1 && time-at>=45))) {
                    spokenAt[art]=time;
                    if(entry && side.Scenes!=null)foreach(string part in side.Scenes)spokenAt[side.Id+"."+part.GetHashCode()]=time;
                    QueueLine("pin.scene",Join(side.Title,seen),0,14f,.3f,"");
                }
            }
            // On pinning, the signs and movement follow a long description.
            float late=entry?12:0;
            if(entry || (same && side.Message!=old.Message)) {
                string sign="pin.signs."+side.Id+"."+side.Message;
                waiting.RemoveAll(delegate(Pending p){return p.Key=="pin.signs";});
                if(side.Message!="" && (!spokenAt.TryGetValue(sign,out at) || time-at>=25)) {
                    spokenAt[sign]=time;
                    QueueLine("pin.signs",Join(side.Title,side.Message),0,8f+late,.3f,"");
                }
            }
            if(options.Pictures==0)return;
            int count=0;
            foreach(var cue in side.Motion) {
                if(cue.Rank==0 || cue.Key=="action.snnoSignal.A.message" || (same && HasAction(old,cue.Key)))continue;
                // Pinning a camera asks to follow it, so a movement can
                // return even when scenes are only described once.
                if(spokenAt.TryGetValue(cue.Key,out at) && time-at<25)continue;
                if(count++>=2)break;
                QueueLine("pin."+cue.Key,Join(side.Title,side.PlaceOf(cue.Key),cue.Text),0,14f+late,.42f,"");
            }
        }
        void Drain() {
            float now=Time.realtimeSinceStartup;
            FlushEcho(now);
            Pending choice=null;
            for(int i=waiting.Count-1;i>=0;i--) {
                Pending p=waiting[i];
                if(p.Expires<now || (p.Owner!="" && (view==null || view.Id!=p.Owner))) {waiting.RemoveAt(i);continue;}
                if(p.Key.StartsWith("circle.")) {
                    var target=view.Find(p.Key);
                    if(target==null || target.Disabled || target==row){waiting.RemoveAt(i);continue;}
                }
                if((p.Key=="signal" || p.Key=="clue") && now-lastKey<.6f)continue;
                if(p.After>now || (p.Priority<3 && (quietUntil>now || overlay!="")))continue;
                if(choice==null || p.Priority>=choice.Priority)choice=p;
            }
            if(reading.Count>0 && (view==null || view.Id!=readingOwner))CancelReading();
            if(reading.Count>0 && now>=quietUntil && overlay=="" && (choice==null || choice.Priority<2)) {
                var part=reading.Dequeue();
                Say(part);
                quietUntil=now+Duration(part);
                return;
            }
            if(choice==null)return;
            waiting.Remove(choice);
            if(choice.Key=="signal")flashes.Unsaid.Clear();
            if(choice.Key=="place" && choice.Place==heardPlace)return;
            if(choice.Key.StartsWith("action.")) {
                if(!options.ActionSpeech || options.Pictures==0)return;
                spokenAt[choice.Key]=now;
                Record(choice.Text);
                RememberStory(choice.Text);
            }
            if(choice.Key.StartsWith("pin.")) {
                if(choice.Key.StartsWith("pin.action."))spokenAt[choice.Key.Substring(4)]=now;
                Record(choice.Text);
                RememberStory(choice.Text);
            }
            string line=choice.Text;
            if(choice.Place!="") {
                if(choice.Place!=heardPlace && line!=choice.Place)line=Join(choice.Place,line);
                heardPlace=choice.Place;
            }
            Say(line);
            quietUntil=Math.Max(quietUntil,now+Duration(line));
        }
        // One line for all the cages waiting to be named. Nothing is lost
        // behind a long description, it goes to the reader's own queue.
        void SayFlashes() {
            if(flashes.Unsaid.Count==0)return;
            string names="";
            foreach(string id in flashes.Unsaid)names=names==""?lampNames[id]:L("choice",names,lampNames[id]);
            QueueLine("signal",options.LedStyle==1?names:L(flashes.Unsaid.Count>1?"flashingMany":"flashing",names),3,20,.2f,"");
        }
        // The subtitle and its clues are one line. Anything else that can be
        // noted is said on its own.
        void SayClues(List<string> words,string owner) {
            string names="";
            foreach(string s in words)names=names==""?s:L("choice",names,s);
            if(names=="" || !options.Alerts)return;
            string text=L(words.Count>1?"newClues":"word",names);
            Record(text);
            var line=waiting.Find(delegate(Pending p){return p.Key=="dialog" && p.Owner==owner;});
            if(line!=null)line.Text=Join(line.Text,text);
            else QueueLine("clue",text,3,8,.15f,owner);
        }
        float Duration(string s) {
            float perSecond=options.Rate*((Words.Language=="ch" || Words.Language=="ko")?0.48f:1f);
            return Mathf.Clamp(s.Length/perSecond,.38f,10f);
        }
        void Picture(string key,string text,string owner) {
            if(text=="")return;
            // A covered scene may reappear inside its repeat guard while
            // the previous description is still waiting for a speech gap.
            waiting.RemoveAll(delegate(Pending p){return p.Key=="scene";});
            lastPicture=text;
            RememberStory(text);
            float at;
            float now=Time.realtimeSinceStartup;
            if(options.Pictures==0 || (spokenAt.TryGetValue(key,out at) && (options.Pictures==1 || now-at<45)))return;
            spokenAt[key]=now;
            Record(text);
            QueueLine("scene",text,1,16f,.2f,owner);
        }
    }
}
