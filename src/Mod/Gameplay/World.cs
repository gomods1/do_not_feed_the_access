using System;
using UnityEngine;
using System.Collections.Generic;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        bool started;
        float oldMoney;
        string lastApp="";
        // The game indexes its fixed panels before hiding them. A global
        // search cannot see inactive objects and walks the entire level.
        // Read this index only in gameplay. It also contains dynamic names
        // that are unsuitable for looking up individual rows or feed text.
        static GameObject Panel(string name) {
            var g=main.objects==null?null:main.objects[name] as GameObject;
            return g?g:Get(name);
        }
        static bool Shown(string name) {return On(Panel(name));}
        void ResetGame() {
            started=wasKnocking=wasRinging=false;
            previousDoorNotes=0;
            knockEnded=-100;
            knockRound=0;
            for(int i=0;i<severity.Length;i++)severity[i]=-1;
            ClearLamps();notices.Clear();contacts.Clear();contactWords.Clear();justNoted="";boardMenu=false;ResetMonitor();ResetClip();openCage=null;tunedCage="";follow.Reset();lampScan=0;lightGoal=lastLight="";
            lastApp="";
        }
        View Gameplay(){
            main player=main.@object;
            var end=Ending();
            if(end!=null)return end;
            var first=Part<firstdayController>(Panel("firstdayContainer"));
            if(first && On(first.gameObject) && first.isActive) {
                string step=Controls.Field<string>(first,"init");
                if(step=="showConditions")return Agreement();
                if(step=="" || step=="firstFadeOut")return new View("wait",L("loading"));
                var installing=new View("install",Label("firstdayText"));
                installing.Description=L("ad.install");
                installing.Message=Label("firstdayinstalling");
                return installing;
            }
            var sheet=Panel("Summary");
            var text=On(sheet) && Mathf.Abs(sheet.transform.position.y)<250?Part<TMPro.TMP_Text>("summaryText"):null;
            if(text && text.enabled && On(text.gameObject) && !string.IsNullOrEmpty(text.text)) {
                // The report is assigned before the fade. TMP's character
                // buffer can still hold yesterday's report for one scan.
                var report=new View("summary",L("report"));
                report.Message=Join(Words.Lines(text.text));
                report.Help="helpSummary";
                report.Description=L(main.day+1==16?"ad.lastDay":"ad.report");
                if(player.endingDay)return report;
                var close=Part<closeSummary>("Summary");
                report.Back=delegate{if(!player.endingDay)Click(close);else Say(L("loading"));};
                report.Add("continue",L("resume"),report.Back).At(close).Lock(player.endingDay).More(report.Message);
                return report;
            }
            if((!started && main.day>main.lastSummary && Time.realtimeSinceStartup-entered<8f) ||
               player.endingDay || main.isInitFromSaving || !main.gameStart || !main.ready || !main.winManager)return new View("wait",L("loading"));
            if(player.isMoving)return null;
            // These sequences cover both halves of the apartment. The game
            // can still update cameras while advancing the clock behind them.
            var transition=TimePassing();
            if(transition!=null) {
                if(started)RefreshStatus();
                return transition;
            }
            if(Controls.Field<bool>(Part<HealthController>("healthContainer"),"endStarted"))
                return new View("healthEnd",L("need.zero"));
            var installer=Part<installingAppInterface>("installingApp");
            if(installer && installer.getState()=="installing" && Label("installingAppText")!="")return new View("appInstall",Label("installingAppText"));
            WatchGame();
            var tut=player.tutorialComponent;
            if(tut && tut.status() && On(tut.gameObject)) {
                var spr=Part<SpriteRenderer>("tutorialControllerImage");
                string tag=!spr?"":spr.sprite==tut.circleTutorial?"circle":spr.sprite==tut.searchTutorial?"search":
                    spr.sprite==tut.searchTutorial2?"double":spr.sprite==tut.wordTutorial?"word":spr.sprite==tut.kitchenTutorial?"room":
                    spr.sprite==tut.contactTutorial?"contact":"";
                var v=new View("tutorial."+tag,L("tutorial"));
                if(tag!="") {
                    v.Description=L("ad.guide."+tag);
                    v.Help="guide."+tag;
                    if(options.Hints)v.Message=L(v.Help);
                }
                v.Reading=DisplayPage(Get("tutorialControllerText"));
                v.Back=delegate{Click(Part<closeTutorialInterface>("tutorialControllerClose"));};
                v.Add("close",L("close"),v.Back).More(v.Reading,v.Description);
                return v;
            }
            if(Shown("prizeHolderPopup") || Shown("itemInfoPopup"))return Alerted(PrizePopup());
            var diary=Part<diaryController>("diaryObject");
            var talk=Conversation();
            if(talk!=null && (!diary || !diary.diaryOpen || diary.keywordClickCallback==null))return talk;
            if(talk==null && player.getDirection()=="right")return Alerted(Apartment());
            var news=Part<newspapperColliderController>("newspapperClick");
            if(diary && diary.diaryOpen)return Alerted(Notebook(diary));
            if(news && news.isOpen)return Alerted(Paper(news));
            var app=main.winManager.getForegroundApp() as AppController;
            if(app && app.isVisible())return Alerted(ApplicationView(app));
            var desk=new View("desk",L("desk"));
            desk.Help="helpDesk";
            desk.Description=L("ad.desk");
            desk.Group=L("apps");
            AddApps(desk,"");
            DeskControls(desk);
            DesktopInfo(desk);
            return desk;
        }
        View Agreement() {
            var a=Part<MonitorAgreement>("MonitorAgreement");
            int num=Controls.Field<int>(a,"currentPage");
            var v=new View("agreement"+num,L("agreement",num));
            v.Help="helpAgreement";
            v.Reading=DisplayPage(Get("MonitorAgreementText"));
            if(num==1)v.Description=L("ad.agreement");
            v.Back=delegate{if(num>1)a.prevPage();else Say(L("edge"));};
            if(num<4) {
                v.Add("next",L("next"),delegate{a.nextPage();}).Value(delegate(int d){if(d>0)a.nextPage();else v.Back();});
                v.Preferred="next";
            } else {
                var check=Part<MonitorCheckbox>("MonitorAgreementAcept");
                if(check && On(check.gameObject)) {
                    Button(v,check,"terms",Checked(Label("MonitorAgreementAceptText"),check.isActive));
                    var ok=Part<MonitorAgreementButton>("MonitorAgreementOk");
                    Button(v,ok,"ok",L("accept")).Lock(!check.isActive).More(check.isActive?"":L("checkFirst"));
                }
            }
            if(num>1)v.Add("prev",L("previous"),v.Back);
            if(v.Reading!="")v.Add("read",L("readBody"),delegate{ReadPage(v.Reading,false);}).More(v.Reading);
            return v;
        }
        static string AppName(string type) {return Words.Has("app."+type)?L("app."+type):L("app");}
        void AddApps(View v,string except) {
            var d=Get("Desktop");
            var bar=Get("desktopBarIconList");
            var icons=bar?bar.GetComponentsInChildren<bariconInterface>():new bariconInterface[0];
            foreach(string name in new[]{"MonitorCameras","Email","Browser","Chat","Calendar","Bank","Shop","Videoplayer","2048"}) {
                var b=Part<desktopButton>(Child(d,"desktop"+name));
                if(name==except)continue;
                var icon=Array.Find(icons,delegate(bariconInterface x){return x.type==name && Controls.Enabled(x);});
                var open=icon?Part<AppController>(name):null;
                bool running=open && open.isOpen() && !icon.isPressed();
                if(!Controls.Enabled(b)) {
                    if(running)Button(v,icon,"app"+name,Join(AppName(name),L(open.isMinimized?"minimized":"running")));
                    continue;
                }
                var installer=b.GetComponent<installAppInterface>();
                if(!installer || !installer.appInstalled)continue;
                string title=AppName(b.type);
                foreach(var t in b.GetComponentsInChildren<TMPro.TMP_Text>()) {
                    if(!t.name.EndsWith("Text"))continue;
                    string actual=TextOf(t.gameObject);
                    if(actual!=""){title=actual;break;}
                }
                string badge=Label(b.gameObject,"unreadMails");
                if(badge!="")title=Join(title,L("unread",badge));
                if(running) {
                    string label=Join(title,L(open.isMinimized?"minimized":"running"));
                    if(!(open is EmailController) || !ResumeLetter(v,icon,(EmailController)open,label))
                        Button(v,icon,"app"+name,label);
                } else if(name=="Browser" && except=="Shop") {
                    // The store is a page in the browser. Opening the icon of
                    // an already foreground browser leaves that page in place.
                    v.Add("app"+name,title,delegate{NewSearch(Part<BrowserController>("Browser"));}).At(b);
                } else v.Add("app"+name,title,delegate{b.openApp();}).At(b);
            }
        }
        static desktopButtonInterface DesktopButton() {
            return Part<desktopButtonInterface>(Child(Get("desktopBar"),"desktopButton"));
        }
        void DesktopInfo(View v) {
            var button=DesktopButton();
            var bar=Part<desktopbarController>("desktopBar");
            if(!bar || !Controls.Enabled(button) || !main.winManager.checkAllHidden())return;
            bool shown=Controls.Field<float>(bar,"mustHideTime")>0;
            var r=Button(v,button,"deskInfo",L("deskInfo"));
            if(!shown)return;
            // This panel is normally off the left edge. Keep its short-lived
            // contents in story review after the native animation closes it.
            v.Message=Labels("desktopInfoText","","1","2","3","4","5");
            r.More(v.Message);
            v.Back=delegate{bar.closeMenu();};
        }
        void WindowControls(View v,AppController app) {
            if(Shown("desktopBlock") || RecordingLock() || main.@object.tutorialMode)return;
            if(v.Find("minimize")==null) {
                var minimize=app.GetComponentInChildren<minimizeButton>();
                if(Controls.Enabled(minimize) && minimize.type==app.type)
                    Button(v,minimize,"minimize",L("minimize",AppName(app.type)));
            }
            if(!main.winManager.checkAllHidden())Button(v,DesktopButton(),"showDesk",L("showDesk"));
        }
        static void CloseApp(AppController app) {
            var close=app.GetComponentInChildren<closeButton>();
            // The native monitor button also disables the camera renderers.
            if(Controls.Enabled(close) && close.type==app.type)Click(close);
            else main.winManager.closeApp(app.type);
        }
        static bool CanTurn() {
            var move=Part<moveScreen>("moveController");
            var safe=Part<safetyNetController>("safetyNet");
            return move && move.userEnabled && (!safe || !safe.clickInWordEnabled());
        }
        void DeskControls(View v) {
            Notifications(v);
            v.Group=L("desk");
            if(Ringing)Button(v,Part<phoneInterface>("phoneObjectManager"),"answer",L("answer"));
            Button(v,Part<diaryCollider>("diary"),"diary",L("diary"));
            Button(v,Part<newspapperCollider>("newspapperClick"),"news",L("news"));
            if(CanTurn())
                v.Add("turn",Join(L("turnRoom"),Knock || DoorNotes>0?DoorName():""),delegate{Turn("right");});
            v.Add("pause",L("pause"),delegate{main.@object.showMenu();});
            if(v.Id=="desk")v.Back=delegate{main.@object.showMenu();};
        }
        View ApplicationView(AppController app) {
            if(lastApp!=app.type) {lastApp=app.type;Log.Info("Foreground "+app.type);}
            View v;
            if(app.type=="2048") {
                v=Board(app);
                if(v.Id!="tiles.menu")return v;
            } else if(app is MonitorCamerasController) {
                v=Monitor((MonitorCamerasController)app);
                if(v.Id!="monitor" && !v.Id.StartsWith("feed."))return v;
            } else if(app is CalendarController)v=Planner((CalendarController)app);
            else if(app is BankController)v=Ledger((BankController)app);
            else if(app is EmailController) {
                v=Mail((EmailController)app);
                if(v.Id!="inbox" && !v.Id.StartsWith("letter."))return v;
            } else if(app is VideoplayerController) {
                v=Playback((VideoplayerController)app);
                if(v.Id=="sendClip" || v.Id=="sendingClip")return v;
            } else if(app is ChatController) {
                v=Chat((ChatController)app);
                if(v.Id.StartsWith("chat.live."))return v;
            } else if(app is BrowserController) {
                v=Browser((BrowserController)app);
                if(v.Id=="product" || v.Id=="orderComplete")return v;
            }
            else v=ObjectView("app."+app.type,app.gameObject,delegate{main.winManager.closeApp(app.type);});
            if(v.Back==null){
                v.Back=delegate{CloseApp(app);};
                v.Add("back",L("close"),v.Back);
            }
            v.AppRows=v.Rows.Count;
            v.Group=L("apps");
            AddApps(v,app is BrowserController && v.Id.StartsWith("shop")?"Shop":app.type);
            WindowControls(v,app);
            DeskControls(v);
            return v;
        }
        // Only use visible renderer-backed controls within the current application.
        View ObjectView(string id,GameObject root,Command back) {
            View v=new View(id,Words.Has(id)?L(id):L("app"));
            v.Back=back;
            if(root) {
                var text=root.GetComponentsInChildren<TMPro.TMP_Text>();
                foreach(var t in text) {
                    var r=t.GetComponent<Renderer>();
                    if(!t.enabled || !r || !r.isVisible || t.color.a<.3f)continue;
                    string msg=TextOf(t.gameObject);
                    if(msg=="")continue;
                    v.Read(t.GetInstanceID().ToString(),msg);
                }
            }
            v.Add("back",L("close"),back);
            return v;
        }
        void WatchGame() {
            Calls();
            DetectNotifications();
            CheckConditions();
            WatchContacts();
            RefreshStatus();
            if(started && options.Alerts && oldMoney!=main.money) {
                string s=L("money",main.money);
                Record(s);QueueLine("money",s,2,12,.3f,"");
            }
            oldMoney=main.money;
            started=true;
        }
        void RefreshStatus() {status.Replace(new[]{TimeLine(),Needs(),L("money",main.money)},false,true);}
        static string Needs() {return L("needs",Amount(0),Amount(1),Amount(2));}
        static string TimeLine() {return L("time",main.day+1,main.hour,main.minutes/5*5);}
        void Hud(string key) {
            if(scene!="MainScene" || !started || !main.@object){Say(L("unavailable"));return;}
            if(key=="m") {
                waiting.RemoveAll(delegate(Pending p){return p.Key=="money";});
                Manual(L("money",main.money));
            }
            if(key=="t")Manual(TimeLine());
            if(key=="h")Manual(Needs());
        }
    }
}
