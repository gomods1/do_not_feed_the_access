using System;
using System.Collections;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string ClipKey(storyController sc,Hashtable data) {
            if(!sc || data==null)return "";
            return sc.getStoryId()+(Convert.ToInt32(data["sceneCam"])==1?".B":".A");
        }
        static string ClipPicture(storyController sc,Hashtable data) {
            string key=ClipKey(sc,data);
            return Words.Has("ad."+key)?L("ad."+key):"";
        }
        static string ClipTime(string display) {
            int seconds;
            if(display.StartsWith("00:") && int.TryParse(display.Substring(3),out seconds))
                return L("clipElapsed",seconds);
            return display;
        }
        // Stop rebuilds the simulation at zero, disables the camera and
        // leaves its last rendered frame on screen. Only keep words and
        // visible poses from that recording. Never follow the live cage.
        VideoplayerController clipPlayer;
        Camera clipCamera;
        Hashtable clipRecording;
        View clipFrame;
        string clipLanguage;
        int sampledFrame=-1;
        void ResetClip() {
            clipPlayer=null;clipCamera=null;clipRecording=null;clipFrame=null;sampledFrame=-1;
        }
        void ObserveClip() {
            if(!clipPlayer)return;
            if(!clipPlayer.isOpen()){ResetClip();return;}
            if(!clipCamera || !clipCamera.isActiveAndEnabled || sampledFrame==Time.frameCount)return;
            if(!Controls.Field<bool>(clipPlayer,"isPlaying") && Controls.Field<int>(clipPlayer,"waitOneFrame")==0)return;
            SampleClip(Controls.Field<storyController>(clipPlayer,"originalOriginalSC"),
                Controls.Field<Hashtable>(clipPlayer,"originalReference"));
        }
        void SampleClip(storyController source,Hashtable data) {
            if(!source || data==null || !clipCamera)return;
            var clone=Controls.Field<storyController>(clipPlayer,"sc");
            int angle=Convert.ToInt32(data["sceneCam"]);
            if(!clone || clone==source || !clone.simCamera || clone.getStoryId()!=source.getStoryId() ||
               angle<0 || angle>=clone.transform.childCount)return;
            string key=ClipKey(source,data);
            var f=new Feed {Key=key,Scene=clone.transform.GetChild(angle).gameObject,Story=clone};
            ReadForeground(f,clipCamera);
            if(clipFrame==null || clipFrame.Id!="clip."+key)clipFrame=new View("clip."+key,"");
            clipFrame.Motion.Clear();
            clipFrame.Movement="";
            clipFrame.Description=f.Description;
            ReadActions(clipFrame,f,clipCamera);
            string clock,plate;
            string text=VisibleSigns(clipFrame,f,clipCamera,out clock,out plate);
            string fuel=key=="crash.A" && !f.Lost && f.Cover==null?FuelMeter(f,clipCamera):"";
            clipFrame.DisplayText=Join(plate,fuel,text,clock==""?"":L("displayTime",clock));
            clipLanguage=Words.Language;
            clipRecording=data;
            sampledFrame=Time.frameCount;
        }
        void ClipScene(View v,VideoplayerController app,storyController source,Hashtable data,bool stopped,string elapsed) {
            if(!source || data==null)return;
            if(clipPlayer!=app)ResetClip();
            clipPlayer=app;
            if(!clipCamera)clipCamera=Part<Camera>(Panel("videoSceneContainerCam"));
            // The first scan can land after the short preview render.
            if(clipCamera && (clipCamera.isActiveAndEnabled || (stopped && elapsed=="00:00" &&
               (!ReferenceEquals(data,clipRecording) || clipLanguage!=Words.Language))))SampleClip(source,data);
            string picture=ClipPicture(source,data);
            if(clipFrame!=null && clipFrame.Id==v.Id && ReferenceEquals(data,clipRecording) && clipLanguage==Words.Language) {
                picture=clipFrame.Description;
                v.Motion.AddRange(clipFrame.Motion);
                v.Movement=clipFrame.Movement;
                v.DisplayText=clipFrame.DisplayText;
            }
            string night=data["nightVision"] is bool && (bool)data["nightVision"]?L("ad.night"):"";
            v.Description=Join(L("ad.player"),night,picture);
            v.Group=L("observation");
            v.Add("scene",L("readScene"),delegate{ReplayScene(v.Description);}).More(v.Description,v.Movement);
            if(v.Movement!="")v.Add("motion",L("activity"),delegate{
                MarkActions(v);
                Manual(v.Movement);
            }).More(v.Movement);
            if(v.DisplayText!="") {
                v.Read("signs",v.DisplayText).More(v.DisplayText);
                v.Note(v.DisplayText);
            }
        }
        View Playback(VideoplayerController app) {
            var original=Controls.Field<storyController>(app,"originalOriginalSC");
            var data=Controls.Field<Hashtable>(app,"originalReference");
            string key=ClipKey(original,data);
            string title=Join(AppName(app.type),original?L("cage",original.getStoryNumber()):"",
                Words.Has("loc."+key)?L("loc."+key):"");
            if(Shown("videoplayerConfirmation")) {
                var confirm=new View("sendClip",L("toTv"));
                confirm.ClipPrompt(covered??view);
                confirm.Message=Join(Label("videoplayeConfirmationText"),Label("videplayerSendingDisclaimer"));
                var no=Part<videoplayerButtonInterface>("videoplayeConfirmationNo");
                confirm.Back=delegate{Click(no);};
                confirm.Preferred="cancel";
                Button(confirm,no,"cancel",L("cancel"));
                Button(confirm,Part<videoplayerButtonInterface>("videoplayeConfirmationYes"),"send",L("toTv"));
                return confirm;
            }
            string caption=Label("videoplayertextCamera");
            if(Controls.Field<bool>(app,"sendInit")) {
                // The native player has locked its pointer and is waiting
                // for its local verdict. Do not expose the taskbar yet.
                string progress=Label("videplayerSendingText");
                var busy=new View("sendingClip",title);
                busy.Message=Join(progress,caption);
                busy.ClipStatus(covered??view,progress,caption);
                busy.Back=delegate{Manual(progress!=""?progress:L("toTv"));};
                return busy;
            }
            var v=new View("clip."+key,title);
            v.Help="helpClip";
            v.Description=L("ad.player");
            var play=Part<videoplayerButtonInterface>("videoplayerPlayButton");
            bool playing=Controls.Field<bool>(app,"isPlaying");
            bool start=play && play.type=="play";
            string signal=Shown("videoplayerSendingGreen")?L("tvGreen"):Shown("videoplayerSendingRed")?L("tvRed"):"";
            string reply=TextOf(Panel("videplayerSendingResponse"));
            string state=L(playing?"playing":start?"stopped":"paused");
            v.Message=Join(state,caption);
            v.ClipStatus(covered??view,state,caption,signal!="" || reply!="");
            v.Group=L("clipControls");
            Button(v,play,"play",L(playing?"pauseClip":start?"playClip":"resume")).Lock(!original || data==null);
            Button(v,Part<videoplayerButtonInterface>("videoplayerStopButton"),"stop",L("stopClip")).Lock(!original || data==null);
            string elapsed=Label("videoplayertextCameraTime");
            v.Read("time",Join(state,ClipTime(elapsed)));
            Passage(v,"caption",caption);
            Links(v,Get("videoplayertextCamera"),caption:true);
            ClipScene(v,app,original,data,start && !playing,elapsed);
            v.Group=L("toTv");
            Button(v,Part<videoplayerButtonInterface>("videoplayerSendButton"),"send",L("toTv"))
                .Lock(data==null || !original).More(Label("videplayerSendingTextSlogan"),signal);
            if(signal!="" || reply!="") {
                // The letter stays on screen as captions and playback
                // change. Read it on arrival and keep a separate replay.
                string label=signal!=""?signal:L("clipReply");
                v.Reading=Words.Document(reply,true);
                v.Add("reply",label,delegate{ReadPage(Join(label,reply),false);}).More(v.Reading);
            }
            return v;
        }
    }
}
