using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        sealed class Feed {
            internal clickCameraCollider Cell;
            internal GameObject Scene;
            internal storyController Story;
            internal string Number, Key, Id;
            internal bool Pinned, Blinking, Waiting,Lost;
            internal ActionCue Cover;
            internal bool HasText(string name) {
                if(Waiting || Lost)return false;
                if(Cover!=null)return Key=="callCenter.A" && (name=="textoPrimerPlano" || name=="textoPrimerPlano2");
                if(Key=="nightHawk.A" && Dim)return name=="texto" || name=="textoFin";
                return true;
            }
            internal int Index;
            // The other angle, when both are read as one cage.
            internal Feed Other;
            internal Feed[] Angles {
                get {
                    if(Other==null)return new[]{this};
                    return string.CompareOrdinal(Key,Other.Key)<0?new[]{this,Other}:new[]{Other,this};
                }
            }
            internal string ViewId {get{return "feed."+(Other==null?Key:Story.getStoryId()+".both");}}
            // Never name a place the player has not been shown yet.
            internal string Place {get{return Waiting?L("noSignal"):Words.Has("loc."+Key)?L("loc."+Key):"";}}
            TemplateScriptController[] scripts;
            internal TemplateScriptController[] Scripts {
                get {return scripts??(scripts=Scene.GetComponents<TemplateScriptController>());}
            }
            internal bool Lit {get{return Blinking || (Other!=null && Other.Blinking);}}
            internal bool InThumbnail {get{return Pinned || (Other!=null && Other.Pinned);}}
            internal string Name {
                get {
                    if(Other!=null)return L("cage",Index);
                    string[] parts=Number.Split('.');
                    return L("cage",parts.Length==2?L("angleNumber",parts[0],parts[1]):Number);
                }
            }
            internal bool Dim {
                get {
                    if(Key!="nightHawk.A" && !Words.Has("dim."+Key))return false;
                    string path=Key=="redFred.A"?"noche3":Key=="nightHawk.A"?"pantallaNegra":
                                    Key=="sheWolf.A"?"cameraBlack":"noche";
                    var veil=Child(Scene,path);
                    var s=veil?veil.GetComponent<SpriteRenderer>():null;
                    return s && s.gameObject.activeInHierarchy && s.enabled && s.sprite && s.color.a>.5f;
                }
            }
            internal string Description {
                get {
                    if(Waiting)return L("ad.waiting");
                    if(Lost)return L("ad.signalLost");
                    if(Cover!=null)return Cover.Text;
                    return Dim?L("dim."+Key):Words.Has("ad."+Key)?L("ad."+Key):"";
                }
            }
            internal string Summary {
                get {
                    string place="";
                    foreach(var a in Angles) {
                        string p=a.Lost?L("signalLost"):a.Place;
                        if(p!=place)place=place==""?p:L("choice",place,p);
                    }
                    return Join(Name,place,Lit?L("blinking"):"",InThumbnail?L("pinned"):"");
                }
            }
        }
        readonly Activity signals=new Activity();
        List<Feed> liveFeeds;
        // The pictures of a cage, each after the name of its place.
        static string[] Pictures(Feed f,string night) {
            var list=new List<string>();
            foreach(var a in f.Angles) {
                string picture=Join(f.Other==null?"":a.Place,a==f?night:"",a.Description);
                if(!list.Contains(picture))list.Add(picture);
            }
            return list.ToArray();
        }
        string cameraLine="",monitorId="",cameraNotice="",cameraSigns="",cameraPlate="";
        bool chorus;
        void ResetMonitor(){chorus=false;heardPlace=shownAngle="";cameraLine=monitorId=cameraNotice=cameraSigns=cameraPlate=meter="";}
        static Feed ReadFeed(clickCameraCollider cell) {
            if(!cell || !cell.getSceneRef())return null;
            var scene=cell.getSceneRef();
            var sc=scene.transform.parent.GetComponent<storyController>();
            if(!sc || sc.getStoryId()=="empty")return null;
            var side=Part<secondarySelectedCameraInterface>("camsSecondarySelectedCam");
            string n=cell.transform.childCount==0?"":TextOf(cell.transform.GetChild(0).gameObject);
            if(n=="")n=cell.numberCamera.ToString();
            string key=sc.getStoryId()+"."+cell.getSelectedCamera();
            var f=new Feed {Cell=cell,Scene=scene,Story=sc,Index=sc.getStoryNumber(),Number=n,Key=key,Id="camera"+n,
                Waiting=sc.checkWaiting(),Pinned=side && side.getScene()==scene};
            var camera=scene.GetComponent<storyCameraInterface>();
            if(camera)ReadForeground(f,camera.cameraObject);
            f.Blinking=Flashing(f);
            return f;
        }
        static List<Feed> Grid() {
            var cells=Get("camsContainerList");
            var list=new List<Feed>();
            if(cells)foreach(var c in cells.GetComponentsInChildren<clickCameraCollider>(true)) {
                Feed f=ReadFeed(c);
                if(f!=null)list.Add(f);
            }
            list.Sort(delegate(Feed a,Feed b){int k=a.Index.CompareTo(b.Index);return k==0?string.CompareOrdinal(a.Number,b.Number):k;});
            return list;
        }
        static bool RecordingLock() {return On(Child(Panel("recItems"),"recSquare"));}
        void GridRows(View v,Feed selected,List<Feed> list,bool recording) {
            v.Group=L("feeds");
            liveFeeds=list;
            lampScan=Time.realtimeSinceStartup+1;
            var side=v.Pinned=ReadPinned(list);
            foreach(var row in list) {
                var f=row;
                if(selected!=null && selected.Story==f.Story && (selected.Scene==f.Scene || selected.Other!=null))continue;
                // In the enlarged view the grid cells are still enabled
                // behind the picture. The visible lamp closes the old
                // feed first, restoring its lighting and render texture.
                Behaviour target=selected==null && Controls.Enabled(f.Cell)?(Behaviour)f.Cell:f.Cell.led;
                var r=Button(v,target,f.Id,f.Summary);
                if(f.Other!=null)r.Do=delegate{
                    var lead=Lead(f);
                    Click(target==f.Cell && Controls.Enabled(lead.Cell)?(Behaviour)lead.Cell:lead.Cell.led);
                };
                r.Lock(!Controls.Enabled(target) || recording);
                r.More(f.Waiting?Label(f.Scene,"tplwaitingCamText"):"");
                r.More(Pictures(f,""));
                if(f.InThumbnail && side!=null) {
                    r.More(side.Movement,side.DisplayText);
                    r.Live=true;
                }
                r.More(L("pinHint"));
                r.Value(delegate(int d){
                    var led=Lead(f).Cell.led;
                    if(!Controls.Enabled(led)){Say(L("unavailable"));return;}
                    var p=Part<secondarySelectedCameraInterface>("camsSecondarySelectedCam");
                    if(p && p.getScene() && (p.getScene()==f.Scene || (f.Other!=null && p.getScene()==f.Other.Scene))) {
                        if(d<0)p.close();else Say(L("alreadyPinned"));
                        return;
                    }
                    if(d>0)Controls.Click(led,1);else Say(L("notPinned"));
                });
            }
        }
        View Monitor(MonitorCamerasController app) {
            if(On(Child(Panel("MonitorRightMenuBuy"),"MonitorLeftMenuPopup")) || Shown("MonitorRightMenuPopup"))return Purchase(app);
            if(Shown("MonitorRightMenuBuy"))return BuyCage(app);
            if(Shown("MonitorRightMenuEnd"))return LeaveClub(app);
            bool recording=RecordingLock();
            var active=Part<selectedCameraInterface>("camsSelectedCam");
            var all=Grid();
            var list=Cages(all);
            var cell=active && main.selectedCamera?active.getCurrentCamera():null;
            var f=cell?all.Find(delegate(Feed feed){return feed.Cell==cell;})??ReadFeed(cell):null;
            openCage=f;
            View v;
            if(f==null) {
                v=new View("monitor",L("monitor",levelController.level,all.Count));
                v.Back=delegate{CloseApp(app);};
                v.Description=L("ad.monitor");
                v.Help="helpGrid";
                ResetMonitor();
                tunedCage="";
            } else {
                // Includes lamp navigation, angle swaps and pointer input.
                positions["monitor"]=f.Id;
                v=Selected(f,active,recording);
            }
            GridRows(v,f,list,recording);
            v.Group=L("tools");
            if(f==null)Unpin(v,recording);
            var night=Part<nightCameraBtn>("MonitorRightMenuNight");
            var record=Part<recCameraBtn>("MonitorRightMenuRec");
            // With two angles, name the one these tools act on.
            string where=f==null || f.Other==null || f.Waiting?"":f.Place;
            if(night)Addon(v,night,"night",At(night.nightModeEnabled()?L("normalVision"):L("night"),where),"MonitorRightMenuNightPadlock");
            if(record)Addon(v,record,"record",At(Shown("recItems")?L("recording"):L("record"),where),"MonitorRightMenuRecPadlock",f);
            Button(v,Part<MonitorButtonInterface>("MonitorButtonsBuy"),"buy",L("buyCage")).Lock(recording);
            Button(v,Part<MonitorButtonInterface>("MonitorButtonsEnd"),"leave",L("leaveClub")).Lock(recording);
            if(f==null)v.Add("back",L("close"),v.Back);
            return v;
        }
        static string At(string tool,string place) {return place==""?tool:L("choice",tool,place);}
        void Unpin(View v,bool busy) {
            var side=Part<secondarySelectedCameraInterface>("camsSecondarySelectedCam");
            if(v.Pinned!=null && side)
                v.Add("unpin",L("unpin",v.Pinned.Title),delegate{side.close();}).Lock(busy);
        }
        void Addon(View v,Behaviour b,string id,string title,string padlock,Feed feed=null) {
            var linked=b.GetComponent<monkeyAppButtonInterface>();
            bool locked=On(Child(b.gameObject,padlock));
            bool recording=id=="record" && Shown("recItems");
            var old=feed==null || locked || recording?null:feed.Story.getRecordedVideo();
            var r=Button(v,b,id,locked?L("unlock",title):old!=null?At(L("replaceClip"),feed.Other==null?"":feed.Place):title);
            if(recording){r.Lock(true);return;}
            if(!locked && (!linked || !linked.clickable || !main.selectedCamera)) {
                r.Lock(true).More(L("openFirst"));
                return;
            }
            if(old==null || r.Disabled)return;
            // Both angles write to the same story. A successful click
            // immediately removes the old notebook entry and snapshot.
            string message=L("replaceClipAsk",L("cage",feed.Index));
            r.More(message,ClipPicture(feed.Story,old)).BoundTo(old);
            r.Do=delegate{
                Ask(message,delegate{
                    if(!feed.Scene || !feed.Story || main.selectedCamera!=feed.Scene ||
                       !ReferenceEquals(old,feed.Story.getRecordedVideo()) ||
                       !linked || !linked.clickable || Shown("recItems") || On(Child(b.gameObject,padlock))) {
                        Say(L("unavailable"));return;
                    }
                    Click(b);
                });
            };
        }
        View Selected(Feed f,selectedCameraInterface panel,bool recording) {
            var v=new View(f.ViewId,f.Summary);
            v.Help="helpFeed";
            v.Angle=f.Other==null?"":f.Key;
            v.ClueKeys=true;
            v.Preferred="scene";
            // The camera is already rendering behind the channel change
            // animation. Wait for the actual snow sprite to clear.
            v.Tuning=Snow("noiseTv");
            // Between the angles of a joined cage there is nothing to wait
            // for. The other picture was already being read.
            if(!v.Tuning)tunedCage=v.Id;
            else if(f.Other!=null && tunedCage==v.Id)v.Tuning=false;
            var goggles=Part<nightCameraBtn>("MonitorRightMenuNight");
            if(v.Tuning)v.Description=L("ad.tuning");
            else {
                var pictures=Pictures(f,goggles && goggles.nightModeEnabled()?L("ad.night"):"");
                v.Description=Join(pictures);
                if(f.Other!=null)v.Scenes=pictures;
            }
            if(f.Other!=null && !v.Tuning) {
                // The game plays its channel noise on every change.
                if(shownAngle!="" && shownAngle!=f.Key)QueueLine("place",f.Place,3,6,.35f,v.Id,f.Place);
                shownAngle=f.Key;
            }
            var close=Part<selectedCameraInterfaceClose>("camsSelectedCamClose");
            bool busy=recording || main.@object.tutorialMode;
            v.Back=delegate{if(busy || !Controls.Enabled(close))Say(L("unavailable"));else close.close();};
            // The enlarged picture and the thumbnail are never the same feed.
            // Close this one, then pin it from its lamp like any other.
            Command pin=delegate{
                var led=f.Cell?f.Cell.led:null;
                if(busy || !Controls.Enabled(close) || !Controls.Enabled(led)){Say(L("unavailable"));return;}
                close.close();
                Controls.Click(led,1);
            };
            v.Group=L("observation");
            if(!v.Tuning)CageActions(v,f);
            v.Add("scene",L("readScene"),delegate{ReplayScene(v.Description);}).More(v.Description,v.Movement)
                .Value(delegate(int d){if(d>0)pin();else Say(L("notPinned"));});
            if(v.Movement!="")v.Add("motion",L("activity"),delegate{
                MarkActions(v);
                Manual(v.Movement);
            }).More(v.Movement);
            var safety=Part<safetyNetController>("safetyNet");
            bool safe=(!safety || (safety.status() as string)!="enabled") && Time.timeScale>0f;
            bool live=false;
            if(!v.Tuning)foreach(var a in f.Angles) {
                live=live || (!a.Waiting && !a.Lost && CameraOf(a));
                string ended=a.Waiting?Label(a.Scene,"tplwaitingCamText"):a.Lost?Label(a.Scene,"tplEndCamera(Clone)"):"";
                if(ended!="" && !v.Message.Contains(ended))v.Message=Join(v.Message,a.Waiting || f.Other==null?"":a.Place,ended);
            }
            if(live) {
                FeedText(v,f,safe);
                if(string.IsNullOrEmpty(f.Story.diaryState) && safe)Objects(v,f);
            } else if(monitorId!="") {
                waiting.RemoveAll(delegate(Pending p){return p.Owner==v.Id;});
                ResetMonitor();
            }
            v.Group=L("tools");
            Button(v,Part<buySecondaryCameraInterface>(Panel("lockCamBuy")),"angle",L("otherAngle"));
            if(f.Other!=null)
                v.Add("otherAngle",L("showAngle",f.Other.Place),delegate{ChooseAngle(f.Other);}).Lock(busy).More(L("showAngleInfo"));
            v.Add("pin",L("pinThis"),pin).Lock(busy).More(L("pinThisInfo"));
            var side=Part<secondarySelectedCameraInterface>("camsSecondarySelectedCam");
            if(side && side.getScene() && (f.Other==null || side.getScene()!=f.Other.Scene))
                v.Add("swap",L("swap"),delegate{panel.interchange();}).Lock(busy);
            v.Add("close",L("grid"),v.Back).Lock(busy);
            return v;
        }
        static string VisibleSigns(View v,Feed f,Camera cam,out string clock,out string plate) {
            var lines=new List<string>();
            clock=plate="";
            foreach(var text in f.Scene.GetComponentsInChildren<TextController>()) {
                if(!f.HasText(text.name))continue;
                var display=text.GetComponent<TMPro.TMP_Text>();
                if(!TextVisible(display,cam) || text.name.ToLowerInvariant().Contains("shadow"))continue;
                string msg=TextOf(text.gameObject);
                if(text.GetComponent<autoTime>()){clock=msg;continue;}
                if(f.Key=="crash.A" && text.GetComponent<MatriculaController>() && msg!=""){plate=PlateText(msg);continue;}
                if(TickerText(v,display)) {
                    msg=ReadTicker(display,cam);
                    if(msg!="")msg=L("signMoving",msg);
                }
                if(msg!="" && !lines.Contains(msg))lines.Add(msg);
            }
            return Join(lines.ToArray());
        }
        void FeedText(View v,Feed f,bool usable) {
            string notice=Label("camsSelectedCamText"),clock="",plate="",signs="";
            bool clockWord=false;
            foreach(var a in f.Angles) {
                var view=CameraOf(a);
                if(!view || a.Waiting || a.Lost)continue;
                string hour,number,text=VisibleSigns(v,a,view,out hour,out number);
                if(clock=="")clock=hour;
                if(plate=="")plate=number;
                if(text!=signs)signs=Join(signs,text);
                clockWord=clockWord || HasClock(a,view);
            }
            var bubble=Part<TMPro.TMP_Text>("textCamera");
            string incoming=f.Cover==null && TextVisible(bubble,Part<Camera>("MainCamera"))?Label("textCamera"):"";
            if(monitorId!=v.Id){string angle=shownAngle;ResetMonitor();monitorId=v.Id;shownAngle=angle;}
            CameraUpdate(v,"notice",ref cameraNotice,notice,true);
            CameraUpdate(v,"signs",ref cameraSigns,signs,false);
            CameraUpdate(v,"plate",ref cameraPlate,plate,false);
            CameraUpdate(v,"dialog",ref cameraLine,incoming,true,f.Other==null?"":f.Place);
            if(incoming!="")v.Read("caption",incoming).More(incoming);
            if(plate!="")v.Read("plate",plate);
            if(f.Key=="crash.A")UpdateMeter(v,f.Cover==null?FuelMeter(f,CameraOf(f)):"");
            if(signs!="")v.Read("signs",signs).More(signs);
            if(clock!="" && (!usable || !string.IsNullOrEmpty(f.Story.diaryState) || !clockWord))v.Read("clock",L("displayTime",clock));
            if(notice!="")v.Read("notice",notice).More(notice);
            v.DisplayText=Join(plate,meter,signs,clock==""?"":L("displayTime",clock));
            v.Note(Join(incoming,v.DisplayText,notice));
            if(usable) {
                v.Group=L("clues");
                if(incoming!="")Links(v,Get("textCamera"),caption:true);
                foreach(var a in f.Angles)
                    if(!a.Waiting && !a.Lost && (a.Cover==null || a.Key=="callCenter.A"))Links(v,a.Scene,CameraOf(a),a);
            }
        }
        void CameraUpdate(View v,string channel,ref string before,string msg,bool urgent,string place="") {
            if(before==msg)return;
            before=msg;
            waiting.RemoveAll(delegate(Pending p){return p.Key==channel;});
            if(msg=="")return;
            // A sign can blink. The same text within seconds is no news.
            float at;
            string sign="sign."+v.Id+"."+msg;
            bool seen=spokenAt.TryGetValue(sign,out at);
            float ago=Time.realtimeSinceStartup-at;
            if(!urgent && seen && ago<10)return;
            // Nor is a chorus. A short answer can be given twice.
            if(channel=="dialog") {
                chorus=seen && ago<25 && msg.Length>12;
                if(chorus)return;
            }
            spokenAt[sign]=Time.realtimeSinceStartup;
            Record(msg);RememberStory(msg);
            if(options.SpeechBubbles)QueueLine(channel,msg,urgent?3:2,urgent?4:9,.12f,v.Id,place);
        }
        static bool Intersects(Camera cam,Bounds box) {
            var a=cam.WorldToViewportPoint(box.min);var b=cam.WorldToViewportPoint(box.max);
            return a.x<=1f && b.x>=0f && a.y<=1f && b.y>=0f && b.z>=cam.nearClipPlane && a.z<=cam.farClipPlane;
        }
        static bool HasClock(Feed f,Camera cam) {
            foreach(var it in f.Scene.GetComponentsInChildren<StoryItemInterface>())
                if(it.wordId=="time" && CanInspect(f,it,cam))return true;
            return false;
        }
        static bool CanInspect(Feed f,StoryItemInterface item,Camera cam) {
            if(f.Lost || f.Waiting || f.Cover!=null || !item || !item.enabled || !item.gameObject.activeInHierarchy || !item.haveWord() ||
                !Controls.Field<bool>(item,"enabledGO") || item.gameObject.layer!=f.Scene.layer ||
                item.transform.parent.gameObject.layer!=f.Scene.layer)return false;
            // The closed shop keeps all its colliders live behind a full-screen
            // StoryItemInterface with no word. The logo on the sign is in
            // front of it. The shop's second copy of the logo is behind it.
            if(f.Key=="nightHawk.A" && f.Dim && item.name!="itemLogoFirst")return false;
            if(f.Key=="callCenter.A" && item.name=="ledBorde" &&
               !TextVisible(Part<TMPro.TMP_Text>(Child(f.Scene,"led")),cam))return false;
            if(f.Key=="diogenesWinnipeg.B" && item.name=="habitacionSecreta" &&
                (f.Dim || !Uncovered(f,cam,item.transform,item.name)))return false;
            var c=item.GetComponent<Collider2D>();
            if(!c || !c.enabled || !Intersects(cam,c.bounds))return false;
            var sprite=item.GetComponent<SpriteRenderer>();
            if(sprite && (!sprite.enabled || sprite.color.a<.05f || !sprite.sprite || !Intersects(cam,sprite.bounds)))return false;
            return item.wordId=="time" || !f.Story.checkKeyword(item.wordId);
        }
        // One list for both angles. The game takes a clue from either one and
        // files it in the same notebook page.
        void Objects(View v,Feed cage) {
            v.Group=L("objects");
            var words=new HashSet<string>();
            foreach(var a in cage.Angles) {
                var cam=CameraOf(a);
                if(cam && a.Cover==null)Objects(v,a,cam,words);
            }
        }
        void Objects(View v,Feed f,Camera cam,HashSet<string> words) {
            foreach(var item in f.Scene.GetComponentsInChildren<StoryItemInterface>()) {
                if(!CanInspect(f,item,cam) || v.OffersClue(f.Story,item.wordId) || !words.Add(item.wordId))continue;
                var info=Controls.Field<Hashtable>(item,"wordInfo");
                string word=item.wordId=="time"?Label("clock"):info==null?"":Clean(main.@object.getString(info["text"] as string));
                if(word=="" || v.Rows.Exists(delegate(Row r){return r.Id.StartsWith("link") &&
                    string.Equals(r.Label,L("word",word),StringComparison.OrdinalIgnoreCase);}))continue;
                string key=item.wordId;
                bool taken=key=="time" && Controls.Field<string>(item,"lastTime")==word;
                v.Add("item."+key,taken?L("noted",word):L("word",word),delegate{
                    if(!item || item.wordId!=key || !CanInspect(f,item,cam) || !Enlarged(f)){Say(L("gone"));return;}
                    bool ok=item.addKeyword();
                    if(ok)Collected(f.Story,key,word);else Say(L("unavailable"));
                }).At(item).Clue(key,false,word).Lock(taken).More(taken?"":L("takeWord"),f.Other==null?"":f.Place);
            }
        }
        View BuyCage(MonitorCamerasController app) {
            var v=new View("cageShop",L("buyCage"));
            v.Preferred="back";
            v.Message=Labels("camsRecordingsBuyCameras","Text1","Price","TotalCameras","TotalCamerasTotal","TextAsk","Feedback","Error");
            v.Back=delegate{app.showOptions();};
            v.Add("back",L("back"),v.Back);
            var ok=Part<okButton>("MonitorRightMenuOkButton");
            Button(v,ok,"buy",L("buyFor",Words.Price(Label("camsRecordingsBuyCamerasPrice")))).More(v.Message);
            return v;
        }
        View Purchase(MonitorCamerasController app) {
            string p=On("MonitorLeftMenuPopup")?"MonitorLeftMenuPopup":"MonitorRightMenuPopup";
            var v=new View("purchase."+p,L("purchase"));
            v.Preferred="cancel";
            v.Message=Labels(p,"Text","ExtraText","Price","Error","Feedback");
            var cancel=Part<buyItemButtonInterface>(p+"CancelButton");
            v.Back=delegate{if(Controls.Enabled(cancel))Click(cancel);else app.showOptions();};
            v.Add("cancel",L("cancel"),v.Back);
            Button(v,Part<buyItemButtonInterface>(p+"OkButton"),"buy",Join(L("accept"),Words.Price(Label(p+"Price")))).More(v.Message);
            return v;
        }
        View LeaveClub(MonitorCamerasController app) {
            var v=new View("leaveClub",L("leaveClub"));
            v.Preferred="back";
            v.Message=Label("camsEndText");
            v.Back=delegate{app.showOptions();};
            v.Add("back",L("back"),v.Back);
            var check=Part<MonitorEndCheckbox>("MonitorEndCheckbox");
            var quit=Part<MonitorEndGame>("MonitorEndButton");
            if(check) {
                Button(v,check,"terms",Checked(L("leaveClub"),check.isActive));
                v.Add("leave",L("leaveClub"),delegate{Ask(v.Message,delegate{Click(quit);});})
                    .At(quit).Lock(!check.isActive || !Controls.Enabled(quit) || !Controls.Field<bool>(quit,"isEnabled"));
            }
            return v;
        }
    }
}
