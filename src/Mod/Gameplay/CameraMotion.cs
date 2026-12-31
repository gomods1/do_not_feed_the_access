using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace DoNotFeedTheAccess {
    internal sealed class ActionCue {
        internal readonly string Key;
        internal readonly int Rank;
        internal ActionCue(string key,int rank) {Key=key;Rank=rank;}
        internal string Text {get{return Words.Get(Key);}}
    }

    public sealed partial class Access {
        // Paths are relative to the selected story camera. Each entry describes a
        // displayed pose or visible object, never a scene number or a scheduled event.
        sealed class Track {
            internal string Path;
            internal bool CoversScene;
            internal readonly Dictionary<string,ActionCue> Frames=new Dictionary<string,ActionCue>();
        }
        static readonly Dictionary<string,List<Track>> tracks=new Dictionary<string,List<Track>>();
        static readonly Dictionary<string,List<Track>> covers=new Dictionary<string,List<Track>>();
        static void LoadActions() {
            tracks.Clear();
            covers.Clear();
            string file=Path.Combine(Log.Dir,"Actions.tsv");
            if(!File.Exists(file))return;
            foreach(string line in File.ReadAllLines(file,Encoding.UTF8)) {
                if(line=="" || line[0]=='#')continue;
                string[] fields=line.Split('\t');
                int rank;
                if(fields.Length!=5 || !int.TryParse(fields[4],out rank) || !Words.Has(fields[3])) {
                    Log.Info("Invalid action record "+line);
                    continue;
                }
                List<Track> group;
                if(!tracks.TryGetValue(fields[0],out group))tracks[fields[0]]=group=new List<Track>();
                Track track=group.Find(delegate(Track x){return x.Path==fields[1];});
                if(track==null) {
                    track=new Track{Path=fields[1]};
                    group.Add(track);
                    // These foreground tracks replace the whole image. The
                    // scene underneath stays active, including clue colliders.
                    switch(track.Path) {
                        case "mano":case "manoEnd":case "manoEndLeft":
                        case "blueScreen":case "camera1BgRoto":case "interferencias":
                            track.CoversScene=true;
                            List<Track> layer;
                            if(!covers.TryGetValue(fields[0],out layer))covers[fields[0]]=layer=new List<Track>();
                            if(track.Path=="interferencias")layer.Insert(0,track);else layer.Add(track);
                            break;
                    }
                }
                track.Frames[fields[2]]=new ActionCue(fields[3],rank);
            }
        }
        static bool InFrame(SpriteRenderer sr,Camera cam) {
            if(!sr || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.color.a<.12f ||
               !sr.sprite || sr.sprite.name=="none" || (cam.cullingMask & (1<<sr.gameObject.layer))==0)return false;
            var b=sr.bounds;
            if(!Intersects(cam,b))return false;
            // Do not call a sliver of a sprite at the edge a person in the room.
            var lo=cam.WorldToViewportPoint(b.min);
            var hi=cam.WorldToViewportPoint(b.max);
            float w=hi.x-lo.x,h=hi.y-lo.y;
            if(w<=0 || h<=0)return false;
            var centre=(lo+hi)*.5f;
            if((w<.86f && (centre.x<.025f || centre.x>.975f)) || (h<.86f && (centre.y<.015f || centre.y>.985f)))return false;
            float x=Mathf.Min(1,hi.x)-Mathf.Max(0,lo.x),y=Mathf.Min(1,hi.y)-Mathf.Max(0,lo.y);
            return x>.22f*Mathf.Min(1,w) && y>.22f*Mathf.Min(1,h);
        }
        static string Pose(Transform actor) {
            Animator component=actor.GetComponent<Animator>();
            if(component && component.enabled && component.runtimeAnimatorController && component.isInitialized) {
                AnimatorClipInfo[] clips=component.GetCurrentAnimatorClipInfo(0);
                if(clips.Length>0 && clips[0].clip)return clips[0].clip.name;
            }
            var anim=actor.GetComponent<animationInterface>();
            return anim?anim.getAnimationName()??"":"";
        }
        static bool VisiblePart(Transform actor,Camera cam) {
            var sr=actor.GetComponent<SpriteRenderer>();
            if(sr)return InFrame(sr,cam);
            foreach(var part in actor.GetComponentsInChildren<SpriteRenderer>())if(InFrame(part,cam))return true;
            return false;
        }
        // These sprites include transparent padding across the whole panning shot.
        static bool FieldInView(Feed f,string path,Camera cam) {
            string item=path.StartsWith("antena")?"antena":path.StartsWith("molino")?"molino/molinoClick":"";
            if(item=="")return true;
            var target=f.Scene.transform.Find(item);
            var area=target?target.GetComponent<Collider2D>():null;
            if(!area || !area.enabled || !Intersects(cam,area.bounds))return false;
            Bounds box=area.bounds;
            float left=cam.WorldToViewportPoint(box.min).x,right=cam.WorldToViewportPoint(box.max).x;
            return Mathf.Min(right,1)-Mathf.Max(left,0)>.38f*Mathf.Min(right-left,1);
        }
        // Some sprites stay active behind opaque scenery. These checks use the
        // visible opening or sweep, never the plot's choice of the next sprite.
        static float HeightInFrame(Feed f,Camera cam,string path) {
            var obj=f.Scene.transform.Find(path);
            if(!obj || !obj.gameObject.activeInHierarchy)return -1;
            var sr=obj.GetComponent<SpriteRenderer>();
            if(!sr || !sr.enabled)return -1;
            return cam.WorldToViewportPoint(sr.bounds.center).y;
        }
        static readonly string[] trucks={"camion1","camion2","camion3","camion4"};
        static readonly ActionCue partialTruck=new ActionCue("ad.truckEdge",0);
        static bool WindscreenInView(SpriteRenderer truck,Camera cam) {
            var box=truck.bounds;
            // The cab occupies the lower right of this isometric sprite.
            Vector3 p=cam.WorldToViewportPoint(box.min+new Vector3(.78f*box.size.x,.42f*box.size.y,0));
            return p.x>.05f && p.x<.94f && p.y>.09f && p.y<.92f;
        }
        static bool PumpHoseCovered(Feed f,Camera cam,Transform actor) {
            var image=actor.GetComponent<SpriteRenderer>();
            if(!image)return false;
            Vector3 p=cam.WorldToViewportPoint(image.bounds.center);
            foreach(string name in trucks) {
                var truck=Part<SpriteRenderer>(Child(f.Scene,name));
                if(!InFrame(truck,cam))continue;
                var box=truck.bounds;
                var a=cam.WorldToViewportPoint(box.min);
                var b=cam.WorldToViewportPoint(box.max);
                // Exclude the open corners above the cab and below the box.
                float x=(p.x-a.x)/(b.x-a.x), y=(p.y-a.y)/(b.y-a.y);
                if(x>.23f && x<.83f && y>.50f-.34f*x && y<.99f-.37f*x)return true;
            }
            return false;
        }
        static bool Uncovered(Feed f,Camera cam,Transform actor,string path) {
            switch(f.Key) {
                case "crash.A":
                    if(path.StartsWith("manguera"))return !PumpHoseCovered(f,cam,actor);
                    return true;
                case "cropCircles.A":return FieldInView(f,path,cam);
                case "diogenesWinnipeg.B":
                    bool lifted=HeightInFrame(f,cam,"cuadro")>.66f;
                    if(path=="cuadro")return !lifted;
                    if(path=="cajaFuerte")return lifted && HeightInFrame(f,cam,"cajaFuerte")<.58f;
                    if(path=="oro" || path=="camara" || path=="habitacionSecreta")
                        return lifted && HeightInFrame(f,cam,"cajaFuerte")>.57f;
                    return true;
                case "youBetYourLife.A":
                    if(!path.StartsWith("transeunte"))return true;
                    // The view of pedestrians stops at the right window frame.
                    var person=actor.GetComponent<SpriteRenderer>();
                    if(!person)return false;
                    float centre=cam.WorldToViewportPoint(person.bounds.center).x;
                    return centre>.03f && centre<.565f;
                case "snMicrowave.A":
                    if(path!="platoMicroondas")return true;
                    var lid=f.Scene.transform.Find("microondas");
                    var pane=lid?lid.GetComponent<SpriteRenderer>():null;
                    return !pane || !InFrame(pane,cam) || pane.sprite.name!="TAPA";
                case "snGaraje.A":
                    // The car is parked behind a moving garage door.
                    if(!path.StartsWith("coche"))return true;
                    float door=HeightInFrame(f,cam,"puerta");
                    return door<0 || door>.81f;
                case "snWarehouse.A":
                    // Shelves hide the lift on the left. Only the gap by the
                    // boxes and the right edge expose its yellow cab.
                    var lift=actor.GetComponent<SpriteRenderer>();
                    return lift && cam.WorldToViewportPoint(lift.bounds.center).x>.74f;
                case "snScanner.A":
                    if(!path.StartsWith("personajes/") && path!="cuadrado/linea")return true;
                    float y=HeightInFrame(f,cam,"cuadrado/linea");
                    return path=="cuadrado/linea"?y>.14f && y<.88f:y>.76f;
                case "snMarquee.A":
                    return main.@object && main.@object.getDayAlpha()<.35f;
            }
            return true;
        }
        static ActionCue VisibleAction(Track t,Feed f,Camera cam) {
            var actor=f.Scene.transform.Find(t.Path);
            if(!actor || !actor.gameObject.activeInHierarchy || !VisiblePart(actor,cam) ||
               !Uncovered(f,cam,actor,t.Path))return null;
            ActionCue cue;
            bool onlyDefault=t.Frames.Count==1 && t.Frames.ContainsKey(".");
            var image=actor.GetComponent<SpriteRenderer>();
            if((!image || !image.sprite || !t.Frames.TryGetValue("#"+image.sprite.name,out cue)) &&
                (onlyDefault || !t.Frames.TryGetValue(Pose(actor),out cue)) &&
                !t.Frames.TryGetValue(".",out cue))return null;
            if(f.Key=="crash.A" && t.Path.StartsWith("camion") && image && !WindscreenInView(image,cam))
                return partialTruck;
            return cue;
        }
        static void ReadForeground(Feed f,Camera cam) {
            if(!cam || f.Waiting)return;
            // An ended feed can have two copies of the native notice. Use
            // one visible backdrop and one live label, never a future flag.
            if(InFrame(Part<SpriteRenderer>(Child(f.Scene,"tplEndCameraGray(Clone)")),cam)) {
                f.Lost=true;
                f.Blinking=false;
                return;
            }
            List<Track> layer;
            if(!covers.TryGetValue(f.Key,out layer))return;
            foreach(Track t in layer) {
                f.Cover=VisibleAction(t,f,cam);
                if(f.Cover!=null)return;
            }
        }
        static void ReadActions(View v,Feed f,Camera cam) {
            List<Track> map;
            if(!cam || f.Waiting || f.Lost || f.Cover!=null || !tracks.TryGetValue(f.Key,out map))return;
            // In this room the unlit overlay still leaves a legible pool of light
            // over the mattress, desk and exit. Other covers obscure the actors.
            if(f.Dim && f.Key!="crystalKitchen.A")return;
            var seen=new HashSet<string>();
            foreach(Track t in map) {
                if(t.CoversScene)continue;
                var cue=VisibleAction(t,f,cam);
                if(cue==null || !seen.Add(cue.Key))continue;
                int next=v.Motion.FindIndex(delegate(ActionCue x){return x.Rank<cue.Rank;});
                if(next<0)v.Motion.Add(cue);else v.Motion.Insert(next,cue);
            }
            if(f.Key=="snScanner.A" && v.Motion.FindAll(delegate(ActionCue a){return a.Rank>0;}).Count>1)
                v.Motion.RemoveAll(delegate(ActionCue a){return a.Rank>0;});
            if(f.Key=="snSkyscraper.A") {
                // Older floors and the original frame remain rendered behind the completed facade.
                bool falling=HasAction(v,"action.snSkyscraper.A.fall") || HasAction(v,"action.snSkyscraper.A.dust");
                if(falling || HasAction(v,"action.snSkyscraper.A.tower"))
                    v.Motion.RemoveAll(delegate(ActionCue a){return a.Key.EndsWith(".frame") || a.Key.EndsWith(".floor") || a.Key.EndsWith(".hook")
                        || (falling && a.Key.EndsWith(".tower"));});
            }
            if(v.Motion.Count==0)return;
            var phrases=new List<string>();
            foreach(var cue in v.Motion)phrases.Add(cue.Text);
            v.Movement=Join(phrases.ToArray());
        }
        // Movement of every angle, each after the name of its place.
        static void CageActions(View v,Feed f) {
            if(f.Other==null){ReadActions(v,f,CameraOf(f));return;}
            foreach(var a in f.Angles) {
                v.Places.Add(new[]{"action."+a.Key+".",a.Place});
                var one=new View("feed."+a.Key,"");
                ReadActions(one,a,CameraOf(a));
                if(one.Motion.Count==0)continue;
                foreach(var item in one.Motion) {
                    var cue=item;
                    int next=v.Motion.FindIndex(delegate(ActionCue x){return x.Rank<cue.Rank;});
                    if(next<0)v.Motion.Add(cue);else v.Motion.Insert(next,cue);
                }
                v.Movement=Join(v.Movement,a.Place,one.Movement);
            }
        }
        static bool HasAction(View v,string key) {
            return v!=null && v.Motion.Exists(delegate(ActionCue x){return x.Key==key;});
        }
        // One signal contains a written card for as little as a single frame.
        // Sample its actual renderer during LateUpdate, then keep the text
        // available for review after the card vanishes.
        bool cardVisible;
        void ObserveCard() {
            if(view==null || view.Id!="feed.snnoSignal.A" || overlay!="" || !main.selectedCamera) {
                cardVisible=false;
                return;
            }
            var card=main.selectedCamera.transform.Find("fondo7");
            var camera=main.selectedCamera.GetComponent<storyCameraInterface>();
            bool shown=card && camera && camera.cameraObject && InFrame(card.GetComponent<SpriteRenderer>(),camera.cameraObject);
            if(shown && !cardVisible) {
                const string key="action.snnoSignal.A.message";
                string msg=L(key);
                RememberStory(msg);
                Record(msg);
                float last;
                if(options.ActionSpeech && options.Pictures!=0 && (!spokenAt.TryGetValue(key,out last) ||
                      Time.realtimeSinceStartup-last>=25)) {
                    QueueLine("card",msg,2,14,.1f,view.Id);
                    spokenAt[key]=Time.realtimeSinceStartup;
                }
            }
            cardVisible=shown;
        }
        void MotionEvents(View before,View now,bool change) {
            if(now.Motion.Count==0 && (before==null || before.Motion.Count==0))return;
            waiting.RemoveAll(delegate(Pending p){return p.Key.StartsWith("action.") && !HasAction(now,p.Key);});
            int count=0;
            foreach(var cue in now.Motion) {
                if(cue.Key=="action.snnoSignal.A.message" || (!change && HasAction(before,cue.Key)))continue;
                float at;
                // First visit is about the rooms. A movement is news each time.
                if(spokenAt.TryGetValue(cue.Key,out at) && Time.realtimeSinceStartup-at<25)continue;
                if(count++>=2 || cue.Rank==0 || !options.ActionSpeech || options.Pictures==0)continue;
                QueueLine(cue.Key,cue.Text,cue.Rank>=3?2:1,14f,cue.Rank>=3?.15f:.42f,now.Id,now.PlaceOf(cue.Key));
            }
        }
        void MarkActions(View currentView) {
            waiting.RemoveAll(delegate(Pending p){return p.Key.StartsWith("action.");});
            if(currentView!=null)foreach(var a in currentView.Motion) {
                spokenAt[a.Key]=Time.realtimeSinceStartup;
                if(a.Key=="action.snnoSignal.A.message")waiting.RemoveAll(delegate(Pending p){return p.Key=="card";});
            }
        }
        void ReplayScene(string s) {
            MarkActions(view);
            waiting.RemoveAll(delegate(Pending p){
                return p.Key=="scene" || (view!=null && p.Owner==view.Id && view.DisplayText!="" &&
                    (p.Key=="plate" || p.Key=="signs" || p.Key=="meter"));
            });
            string text=view==null?s:Join(s,view.Movement,view.DisplayText);
            Manual(text==""?L("empty"):text);
        }
    }
}
