using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        View Loading() {
            var v=new View("loading",L("loading"));
            var tip=Part<TMP_Text>("blackScreenTipMenu");
            v.Message=Join(Label("blackScreenTextMenu"),tip && tip.color.a>.5f?TextOf(tip.gameObject):"");
            return v;
        }
        View Menu() {
            GameObject root=Get("menu");
            if(!root)return null;
            MenuController menu=Part<MenuController>(root);
            if(!menu)return null;
            bool pause=scene=="MainScene";
            if(On(Child(root,"menuMain"))) {
                View v=new View(pause?"pause":"title",L(pause?"pause":"title"));
                if(!pause)v.Description=L("ad.title");
                v.Help="helpMenu";
                if(pause)v.Back=delegate{main.@object.hideMenu();};
                v.Group=L("game");
                var items=Child(root,"menuMain").GetComponentsInChildren<menuTextOption>();
                foreach(string type in new[]{"continue","load","new","options","shortcuts","credits","exit"}) {
                    if(type=="options")v.Group=L("other");
                    if(type=="exit")v.Add("access",L("settings"),delegate{SetOverlay("settings");});
                    foreach(var b in items)if(b.type==type) {
                        string label=TextOf(b.gameObject);
                        if(label=="")label=L(type);
                        Button(v,b,type,label);
                    }
                }
                return v;
            }
            string name=null;
            foreach(string k in new[]{"New","Options","Exit","Load","Shortcuts","Credits"})
                if(On(Child(root,"menu"+k))){name=k;break;}
            if(name==null)return null;
            var panel=Child(root,"menu"+name);
            var sub=new View("menu"+name,L(name.ToLowerInvariant()));
            sub.Help="helpMenu";
            sub.Back=delegate{menu.click();menu.showMainMenu();};
            if(name=="New") {
                sub.Message=Join(Label("menuNewOptionHeader"),Label("menuNewOption_disclaimer"));
                sub.Help="helpNew";
                var easy=Part<menuCheckBoxEasyMode>("menuNewOptionEasyMode_check");
                if(easy && On(easy.gameObject)) {
                    var toggle=easy.transform.GetChild(0);
                    string desc=Label("menuNewOptionEasyMode");
                    int split=desc.IndexOfAny(new[]{':','：'});
                    Button(sub,easy,"difficulty",Checked(split>0?desc.Substring(0,split):L("easy"),toggle.gameObject.activeSelf)).More(split>0?desc.Substring(split+1):desc,L("easyInfo"));
                }
                for(int i=1;i<=4;i++) {
                    var face=Part<menuImageOption>("menuNewOption"+i);
                    if(!face)continue;
                    string image=Avatar(face.gameObject);
                    string label=L("profile",i,image);
                    var captured=face;
                    sub.Add(face.name,label,delegate{
                        if(On("menuNewOption_disclaimer"))Ask(Join(Label("menuNewOption_disclaimer"),label),delegate{Click(captured);});
                        else Click(captured);
                    }).At(face).Lock(!Controls.Enabled(face));
                }
            } else if(name=="Options") {
                sub.Help="helpOptions";
                sub.Group=L("display");
                foreach(int i in new[]{1,2,3,7,4,5,6}) {
                    if(i==4)sub.Group=L("sound");
                    if(i==6)sub.Group=L("other");
                    string id="menuOption"+i;
                    if(!On(id))continue;
                    string label=Label(id);
                    GameObject g=Get(id+"_1");
                    if(i==2 || i==3 || i==7) {
                        Behaviour check=i==7?(Behaviour)Part<menuCheckBoxTutorial>(g):Part<menuCheckBox>(g);
                        if(check)Button(sub,check,id,Checked(label,On(Child(g,"check"))));
                    } else {
                        int option=i;
                        string value=(i==4||i==5)?Controls.Field<int>(menu,i==4?"musicPointer":"fxPointer").ToString():TextOf(g);
                        // The shipped Korean menu names English even when the
                        // selected locale and every other label are Korean.
                        if(i==6 && (Words.Language=="ko" || value==""))value=L("languageName");
                        sub.Read(id,L("choice",label,value)).Value(delegate(int by){
                            menu.slide();
                            if(option==1){if(by>0)menu.nextResolution();else menu.prevResolution();}
                            if(option==4){if(by>0)menu.nextMusic();else menu.prevMusic();}
                            if(option==5){if(by>0)menu.nextFx();else menu.prevFx();}
                            if(option==6){if(by>0)menu.nextLang();else menu.prevLang();}
                        }).More(L("adjust"));
                    }
                }
                Button(sub,Part<menuTextOption>("menuOptionApply"),Label("menuOptionApply"));
                sub.Add("access",L("settings"),delegate{SetOverlay("settings");});
                sub.Read("version",Label("menuOptionVersion"));
            } else if(name=="Exit") {
                sub.Message=Label("menuExitText");
                foreach(string key in new[]{"menuExitNo","menuExitYes"})Button(sub,Part<MenuExit>(key),Label(key));
                sub.Preferred="menuExitNo";
                return sub;
            } else if(name=="Load") {
                sub.Help="helpLoad";
                string desc=Join(Label("menuLoad_day"),Label("menuLoad_easyMode"),Label("menuLoad_disclaimer"));
                var info=sub.Read("day",desc).Value(delegate(int d){
                    var arrow=Part<menuLoadOption>(d>0?"menuLoad_next":"menuLoad_prev");
                    if(Controls.Enabled(arrow))Click(arrow);else Say(L("edge"));
                });
                for(int n=1;n<=4;n++)if(On("menuLoad_profile"+n)) info.More(Avatar(Get("menuLoad_profile"+n)));
                foreach(string k in new[]{"level","cameras","money"})info.More(Join(Label("menuLoad_"+k),Label("menuLoad_"+k+"Q")));
                var go=Part<menuLoadOption>("menuLoad_load");
                sub.Add("load",Label("menuLoad_load"),delegate{
                    if(On("menuLoad_disclaimer"))Ask(desc,delegate{Click(go);});
                    else Click(go);
                }).At(go).Lock(!Controls.Enabled(go));
            } else if(name=="Credits") {
                TMP_Text text=Part<TMP_Text>("menuCreditsText");
                string heading=Label("menuCreditsTextHeader");
                sub.Read("page",L("creditsPage",heading,text.pageToDisplay,text.textInfo.pageCount)).Value(delegate(int d){
                    Click(Part<menuCreditsArrow>(d>0?"menuCredits_next":"menuCredits_prev"));
                }).More(CreditLines(text));
                sub.Help="helpCredits";
            } else {
                for(int n=1;n<=10;n+=2) {
                    string k="menuShortcuts"+n;
                    sub.Read(k,Join(Label(k),n==3?L("helpTab"):Label("menuShortcuts"+(n+1))));
                }
                sub.Note(L("helpMove"));
            }
            sub.Add("back",L("back"),sub.Back);
            return sub;
        }
        static string CreditLines(TMP_Text t) {
            var info=t.textInfo;
            if(info==null || t.pageToDisplay<=0 || t.pageToDisplay>info.pageCount)return "";
            var section=info.pageInfo[t.pageToDisplay-1];
            var content=new System.Text.StringBuilder();
            for(int i=section.firstCharacterIndex;i<=section.lastCharacterIndex && i<info.characterCount;i++)
                content.Append(info.characterInfo[i].character);
            return content.ToString();
        }
        static string Avatar(GameObject g) {
            if(!g)return "";
            foreach(SpriteRenderer s in g.GetComponentsInChildren<SpriteRenderer>()) {
                string key=SpriteOf(s.gameObject);
                if(key.Contains("Flor"))return L("flower");
                if(key.Contains("Pato"))return L("duck");
                if(key.Contains("Robot"))return L("robot");
                if(key.Contains("Jenjibre"))return L("ginger");
            }
            return "";
        }
    }
}
