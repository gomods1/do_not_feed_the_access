using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        View view;
        Row row;
        string overlay="", owner="", request="", ask="", beforeHelp="";
        View helpSource,covered;
        readonly ReplyClock replyClock=new ReplyClock();
        Command confirm;
        float refreshAfter, lastAction, repeatAt;
        KeyCode held;
        bool heldControl,repeatFocus;
        readonly Dictionary<string,string> positions=new Dictionary<string,string>();
        readonly HashSet<string> hinted=new HashSet<string>();
        static readonly KeyCode[] Watch={KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,
            KeyCode.UpArrow,KeyCode.DownArrow,KeyCode.LeftArrow,KeyCode.RightArrow,
            KeyCode.Tab,KeyCode.PageUp,KeyCode.PageDown,KeyCode.Home,KeyCode.End,
            KeyCode.Return,KeyCode.KeypadEnter,KeyCode.Backspace,KeyCode.Escape,
            KeyCode.R,KeyCode.H,KeyCode.T,KeyCode.M,KeyCode.Space,KeyCode.F10,KeyCode.C};
        static readonly string[] Actions={"help","prompt","hold","stopSounds",
            "up","down","left","right","tab","prev","tab","home","end",
            "enter","enter","back","escape","r","h","t","m","space","f10","c"};
        void Reset() {
            Leave();
            ClearEcho();
            CancelReading();
            roots.Clear();positions.Clear();waiting.Clear();lastPicture="";
            focus.Replace(new string[0],true);page.Replace(new string[0],false);
            status.Replace(new string[0],false);current=focus;
            view=null;row=null;overlay="";owner="";request="";confirm=null;
            covered=helpSource=null;beforeHelp="";
            replyClock.Warning(null,false);
            replyClock.AllowSelection();
            held=KeyCode.None;
            refreshAfter=entered+.35f;
            nextScan=refreshAfter;
            ResetGame();
        }
        void InputFrame() {
            if(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)){held=KeyCode.None;return;}
            bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
            bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            if(!ctrl && !shift && CameraKeysActive() && !main.@object.debugMode && Input.anyKeyDown) {
                string command=CameraInput();
                if(command!="") {
                    held=KeyCode.None;
#if TEST
                    Log.Info("Window camera key "+command);
#endif
                    InputKey(command);
                    return;
                }
            }
            if(!ctrl && !shift && scene=="MainScene" && Input.GetKeyDown(KeyCode.L) && main.@object && !main.@object.debugMode) {
                held=KeyCode.None;
#if TEST
                Log.Info("Window key L");
#endif
                InputKey("l");
                return;
            }
            // Releasing Control before the arrow mustn't turn review into
            // navigation. Only repeat the chord that began on this screen.
            if(held!=KeyCode.None && (!Input.GetKey(held) || ctrl!=heldControl))held=KeyCode.None;
            for(int i=0;i<Watch.Length;i++) {
                KeyCode k=Watch[i];
                bool down=Input.GetKeyDown(k);
                if(down) {
                    bool arrow=k==KeyCode.UpArrow || k==KeyCode.DownArrow || k==KeyCode.LeftArrow || k==KeyCode.RightArrow;
                    held=arrow && (view==null || view.Id!="tiles")?k:KeyCode.None;
                    heldControl=ctrl;
                    repeatAt=Time.realtimeSinceStartup+.5f;
                }
                else if(held==k && Input.GetKey(k) && Time.realtimeSinceStartup>=repeatAt) {
                    repeatAt=Time.realtimeSinceStartup+.18f;
                } else continue;
                string action=Actions[i];
                if((action=="space" || action=="f10") && overlay=="")return;
                if(k==KeyCode.Tab && shift)action="prev";
                if(k==KeyCode.C) {
                    if(ctrl || !CanFindClue(shift))return;
                    if(shift)action="shift+c";
                }
#if TEST
                Log.Info("Window key "+k+" ctrl="+ctrl+" shift="+shift+" action="+action);
#endif
                InputKey(ctrl?"ctrl+"+action:action);
                return;
            }
        }
        void Leave() {
            if(row!=null && row.Target && row.Target.gameObject.activeInHierarchy && Hoverable(row.Target))
                try{Controls.Invoke(row.Target,"OnMouseExit");}catch(Exception e){Log.Info("Exit hover "+e.Message);}
        }
        static bool Hoverable(Behaviour b) {
            return b is menuTextOption || b is menuImageOption || b is menuLoadOption || b is MenuExit;
        }
        void Focus(Row next,bool speak) {
            if(speak)ClearEcho();
            if(row!=next)Leave();
            row=next;
            if(row==null) {
                focus.Replace(new string[0],true);
                current=page;
                return;
            }
            positions[view.Id]=row.Id;
            if(Controls.Enabled(row.Target) && Hoverable(row.Target))
                try{Controls.Invoke(row.Target,"OnMouseEnter");}catch(Exception e){Log.Info("Enter hover "+e.Message);}
            focus.Replace(row.Details,true);
            focus.Cursor=0;
            current=focus;
            if(speak) {
                Say(row.Label);
                quietUntil=Mathf.Max(quietUntil,Time.realtimeSinceStartup+Duration(row.Label));
            }
        }
        void Navigate(Row next,string group="") {
            replyClock.AllowSelection();
            Focus(next,false);
            MoveEcho(group,false);
        }
        View BaseView() {
            if(scene=="Video")return new View("video",L("intro"));
            if(scene=="StartScene" || scene=="MainScene") {
                if((scene=="StartScene" || (main.@object && main.@object.menuOpen)) && On("MainCameraLoading"))return Loading();
                if(scene=="StartScene" || (main.@object && main.@object.menuOpen))return Menu();
                if(main.@object)return Gameplay();
            }
            return null;
        }
        void Scan(bool quietReturn=false) {
            if(Time.realtimeSinceStartup<refreshAfter)return;
            View raw=BaseView();
            if(raw==null)return;
            bool warn=replyClock.Warning(raw,options.Hold);
            if(overlay!="" && (raw.Id!=owner || raw.PromptChanged(covered))) {
                overlay="";confirm=null;covered=helpSource=null;beforeHelp="";
            }
            View v=overlay==""?raw:Overlay(raw);
            if(v==null)return;
            bool change=view==null || v.Id!=view.Id;
            // Return to the same control after Help or Cancel. If a timed
            // prompt changed under the overlay, treat it as a new prompt.
            var underlay=covered;
            bool restored=overlay=="" && v.SameContent(underlay);
            // F2 and F3 supply their own announcement on leaving an overlay.
            bool quietRestore=restored && quietReturn;
            if(overlay=="")covered=null;
            string desired=request;
            if(restored && desired=="")positions.TryGetValue(v.Id,out desired);
            if(!restored && v.Choice && (change || !view.Choice))desired=v.Urgent;
            if(desired==null)desired="";
            if(desired=="") {
                if(!change && row!=null)desired=row.Id;
                else if(v.Preferred!="")desired=v.Preferred;
                else positions.TryGetValue(v.Id,out desired);
            }
            // An alert sits among the shell controls, so going to it on
            // purpose must not land on the first row of the application.
            Row pick=change && !restored && request==""?v.OnReturn(desired):v.Find(desired);
            if(v.Id=="inbox" && request=="" && (!change || restored)) {
                var previousInbox=restored?underlay:view;
                var lastMail=restored?underlay.Find(desired):row;
                pick=v.FollowMail(lastMail,pick,previousInbox.Rows.IndexOf(lastMail));
            }
            if(!change && row!=null && desired==row.Id && (row.ClueKey!=null || row.Id=="missingClue"))
                pick=v.PreserveClue(row,view.Rows.IndexOf(row),pick);
            else if(restored && desired!="") {
                var prior=underlay.Find(desired);
                if(prior!=null)pick=v.PreserveClue(prior,underlay.Rows.IndexOf(prior),pick);
            }
            if(pick==null && v.Choice)pick=v.Find(v.Urgent);
            if(pick==null && v.Rows.Count>0)pick=v.Rows[0];
            replyClock.Observe(restored?underlay:view,v,pick,Time.realtimeSinceStartup);
            bool followed=!change && v.Id=="inbox" && row!=null && row.SameEntry(pick) &&
                row.Id.StartsWith("mail") && pick.Id.StartsWith("mail") && row.Label==pick.Label;
            if(followed)positions[v.Id]=pick.Id;
            bool newRow=change || (row==null)!=(pick==null) || (row!=null && !followed && !row.SameControl(pick));
            bool changedMessage=!change && view.Message!=v.Message && v.Message!="";
            if(changedMessage && view.Choice && v.Choice &&
               view.Message.Replace(L(options.Hold?"timedReply":"frozenReply"),L(options.Hold?"frozenReply":"timedReply"))==v.Message)
                changedMessage=false; // F3 already read the changed timer setting.
            string delta=v.Message;
            if(changedMessage && view.Message!="" && v.Message.StartsWith(view.Message,StringComparison.Ordinal))
                delta=v.Message.Substring(view.Message.Length).TrimStart(' ','.','。','*');
            if(changedMessage && v.ChangeText!=null) {
                // The rest of the text is still available in review.
                delta=v.ChangeText;
                if(delta=="")changedMessage=false;
            }
            bool newArt=!change && view.Description!=v.Description && v.Description!="";
            bool sameRecord=!change && pick!=null && pick.Id=="record" && row!=null && row.Id==pick.Id;
            if(overlay=="" && (change || (view.Description!="" && v.Description=="")))lastPicture="";
            if(newRow){Leave();row=null;}
            var previous=view;
            view=v;
            request="";
            var lines=new List<string>();
            if(v.Message!="")lines.AddRange(Words.Lines(v.Message));
            if(v.Reading!="")lines.AddRange(Words.Lines(v.Reading));
            if(v.Description!="")lines.AddRange(Words.Lines(v.Description));
            if(v.Movement!="")lines.AddRange(Words.Lines(v.Movement));
            lines.AddRange(v.Content);
            bool liveCamera=!change && (v.Id.StartsWith("feed.") || v.Id.StartsWith("clip.")) && v.Message==previous.Message &&
                v.Reading==previous.Reading && v.Description==previous.Description;
            page.Replace(lines,false,liveCamera);
            if(change)page.Cursor=-1;
            bool picking=overlay=="number";
            if(change) {
                ClearEcho();
                held=KeyCode.None;
#if TEST
                Log.Info("View "+v.Id+" "+v.Title+" rows="+v.Rows.Count);
#endif
                if(picking) {
                    if(v.Message!="")Manual(v.Message);
                } else if(!quietRestore && lightGoal=="") {
                    string hint=options.Hints && v.Help!="" && hinted.Add(v.Help)?L("hint"):"";
                    string onEntry=v.EntryText??v.Message;
                    string msg=restored?v.Title:Join(v.Title,onEntry,hint);
                    if(!restored)Announce(msg);
                    else Say(msg);
                    if(!restored && onEntry!="")RememberStory(onEntry);
                    quietUntil=Time.realtimeSinceStartup+Duration(msg)+(pick==null?0:Duration(pick.Label));
                }
                if(!restored && v.Scenes!=null)foreach(string part in v.Scenes)
                    spokenAt[v.Id+"."+part.GetHashCode()]=Time.realtimeSinceStartup;
                if(restored || v.Tuning)lastPicture=v.Description;
                else if(v.Description!="")Picture(v.Id+"."+v.Description.GetHashCode(),v.Description,v.Id);
            } else if(changedMessage && picking)Manual(v.Message);
            else if(changedMessage) {
                Announce(delta);
                RememberStory(delta);
                quietUntil=Mathf.Max(quietUntil,Time.realtimeSinceStartup+Duration(delta));
            }
            if(newArt && v.Tuning)lastPicture=v.Description;
            else if(newArt) {
                string seen=v.ArtSince(previous);
                Picture(v.Id+"."+seen.GetHashCode(),seen,v.Id);
                lastPicture=v.Description;
            }
            if(!restored && (change || previous.Reading!=v.Reading))
                DocumentChanged(change?"":previous.Reading,v.Reading,change);
            MotionEvents(restored?underlay:previous,v,change && !restored);
            PinnedEvents(restored?underlay:previous,v);
            CueClues(restored?underlay:previous,v,change && !restored);
            NewCircles(restored?underlay:previous,v,pick);
            bool typing=!change && v.Id.StartsWith("chat.live.") && pick!=null && row==null &&
                previous.Rows.Count>0 && (pick.Id=="waiting" || pick.Id=="skip") &&
                (previous.Rows[0].Id=="waiting" || previous.Rows[0].Id=="skip");
            bool availability=pick!=null && v.Id.StartsWith("chat.review.") &&
                (pick.Id.StartsWith("person") || pick.Id.StartsWith("start"));
            // Following a conversation changes the angle under these tools.
            if(!change && pick!=null && v.Angle!=previous.Angle && (pick.Id=="record" || pick.Id=="night" || pick.Id=="otherAngle"))
                availability=true;
            if(newRow && picking) {
                Focus(pick,false);
                MoveEcho("",true);
            } else if(newRow || ((repeatFocus || availability) && pick!=null && row!=null && !row.Collected && pick.Label!=row.Label))
                Focus(pick,!typing && !quietRestore && lightGoal=="" && FocusUpdate(v,pick,sameRecord));
            else {
                row=pick;
                if(row!=null)focus.Replace(row.Details,true,row.Live || (liveCamera && (row.Id=="scene" || row.Id=="motion")));
            }
            repeatFocus=false;
            if(warn && options.Alerts)Announce(L("replyWarning",raw.Seconds));
        }
        void InputKey(string key) {
            if(scene=="Video" && key=="escape")return;
            Hooks.KeyboardUsed();
            // Any other key takes over from a trip to a flashing cage.
            if(key=="l")lightGoal="";
            else if(lightGoal!="")EndTravel("");
            lastKey=Time.realtimeSinceStartup;
            if(key!="up" && key!="down" && key!="home" && key!="end" && key!="tab" && key!="prev" && key!="l")
                ClearEcho();
            if(key=="stopSounds"){signals.StopSounds();Cues.Clear();return;}
            if(key=="ctrl+r" || key=="ctrl+up" || key=="ctrl+down" || key=="ctrl+right" || key=="ctrl+left" ||
               key=="up" || key=="down" || key=="prev" || key=="tab" || key=="home" || key=="end")CancelReading();
            if(key=="ctrl+r"){
                if(view!=null && view.CameraCaptions)Scan();
                ReplayScene(lastPicture);return;
            }
            if(key=="ctrl+h" || key=="ctrl+m" || key=="ctrl+t"){Hud(key.Substring(5));return;}
            if(key.StartsWith("ctrl+")) {
                string k=key.Substring(5);
                if(k=="up" || k=="down" || k=="left" || k=="right")ReviewKey(k);
                return;
            }
            if(Time.realtimeSinceStartup<refreshAfter)return;
            if(scene=="MainScene" && main.@object && !main.endingGame && main.@object.isMoving)return;
            var old=view;var oldRow=row;
            Scan();
            if(view==null)return;
            if(key=="help" || (overlay=="help" && key=="enter")) {
                SetOverlay(overlay=="help"?"":"help");return;
            }
            if(overlay!="" && covered!=null && (covered.Choice || overlay=="number" || (overlay=="help" && beforeHelp=="number")) && (key=="hold" || key=="prompt")) {
                // A ten-second warning also applies in a confirmation or
                // its Help. Cancel the overlay without activating its row.
                overlay=beforeHelp="";
                confirm=null;helpSource=null;
                Scan(true);
            }
            else if(key=="prompt" && (overlay=="help" || overlay=="confirm") && covered!=null && AlertWaiting()) {
                // Help and unanswered questions close without doing anything.
                overlay=beforeHelp="";
                confirm=null;helpSource=null;
                Scan(true);
            }
            if((overlay=="" && scene=="MainScene" || overlay=="settings" && key=="hold") && PromptKey(key))return;
            if(key=="c" || key=="shift+c") {
                if(CanFindClue(key=="shift+c"))FindClue(key=="shift+c");
                return;
            }
            if(key=="l"){GoToLight();return;}
            if(CameraKeysActive() && CameraKey(key))return;
            if(overlay=="" && view.Id=="tiles" && BoardKey(key))return;
            if(key=="r") {Manual(row==null?Join(view.Title,view.Message):row.Label);return;}
            if(key=="escape" || key=="back") {
                if(view.Back!=null)Act(view.Back,false);else Say(L("top",view.Title));return;
            }
            if(row==null) {Say(Join(view.Title,view.Message));return;}
            int n=view.Rows.Count;
            int i=view.Rows.IndexOf(row);
            if(key=="up" || key=="down" || key=="home" || key=="end") {
                int next=key=="home"?0:key=="end"?n-1:(i+(key=="up"?-1:1)+n)%n;
                Navigate(view.Rows[next]);return;
            }
            if(key=="tab" || key=="prev") {
                List<string> groups=new List<string>();
                foreach(Row item in view.Rows)if(!groups.Contains(item.Group))groups.Add(item.Group);
                int gi=(groups.IndexOf(row.Group)+(key=="tab"?1:-1)+groups.Count)%groups.Count;
                if(groups.Count==1){Say(L("oneSection"));return;}
                Navigate(view.Rows.Find(delegate(Row a){return a.Group==groups[gi];}),groups[gi]);
                return;
            }
            if(key=="enter" || key=="left" || key=="right") {
                if(old!=null && (old.Id!=view.Id || oldRow==null || !oldRow.SameControl(row) || (row.Id.StartsWith("reply") && oldRow.Label!=row.Label)))return;
                if(row.Disabled || (old.Angle!=view.Angle && (row.Id=="record" || row.Id=="night"))){Say(row.Label);return;}
                if(key=="enter" && replyClock.Protect(view,options.Hold,Time.realtimeSinceStartup)) {
                    Manual(Join(L("freshReply"),row.Label));return;
                }
                if(key!="enter" && row.Adjust!=null) {
                    Act(delegate{row.Adjust(key=="left"?-1:1);},true);return;
                }
                if(key=="enter" && row.Do!=null){Act(row.Do,true);return;}
                if(row.Adjust!=null)Say(L("adjust"));
                else Say(row.Details.Count>1?L("detailsHint"):row.Label);
            }
        }
        void Act(Command command,bool again) {
            try {command();}
            catch(Exception e){Log.Info("Action error "+e); Say(L("unavailable"));}
            lastAction=Time.realtimeSinceStartup;
            refreshAfter=lastAction+.105f;
            nextScan=refreshAfter;
            repeatFocus=again;
        }
        void SetOverlay(string kind) {
            if(overlay=="") {owner=view.Id;covered=view;}
            if(overlay=="help" && kind==""){overlay=beforeHelp;helpSource=null;nextScan=0;return;}
            if(kind=="help"){beforeHelp=overlay;helpSource=view;}
            overlay=kind;
            if(kind!="confirm" && kind!="help")confirm=null;
            if(kind=="help" || kind=="confirm")positions.Remove(kind);
            nextScan=0;
        }
        void Ask(string message,Command action) {
            ask=message; SetOverlay("confirm");confirm=action;
        }
    }
}
