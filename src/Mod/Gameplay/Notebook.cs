using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string NoteLabel(keywordInterface kw) {
            if(!kw)return "";
            if(kw.isImage)return L("videoNote");
            string label=TextOf(kw.gameObject);
            if(label=="")label=Clean(kw.text);
            if(label=="")label=GameWord(kw.textId);
            return label;
        }
        static string PageName(storyController sc) {
            if(!sc || sc.getStoryId()=="empty")return L("diary");
            string key="loc."+sc.getStoryId()+".A";
            return Join(L("cage",sc.getStoryNumber()),Words.Has(key)?L(key):"");
        }
        // Only use membership for drawn circles, and only for words already on the visible page.
        static Dictionary<string,string> Associations(storyController sc,GameObject pg) {
            var names=new Dictionary<string,string>();
            var data=sc.getStoryData()["diaryConfig"] as Hashtable;
            var zones=data==null?null:data["zones"] as UnityScript.Lang.Array;
            for(int i=0;zones!=null && i<zones.length;i++) {
                var zone=(Hashtable)zones[i];
                string id=zone["circle"] as string;
                if(id==null || !On(Child(pg,id)))continue;
                string name=L("circle",i+1);
                names[id]=name;
                var list=zone["words"] as UnityScript.Lang.Array;
                for(int j=0;list!=null && j<list.length;j++)
                    if(list[j] is string)names[(string)list[j]]=name;
            }
            return names;
        }
        View Notebook(diaryController d) {
            var sc=d.getActiveStory();
            string id=sc?sc.getStoryId():"";
            var pg=Child(d.gameObject,"diaryStory/diary"+id);
            bool choosing=d.keywordClickCallback!=null;
            var v=new View("diary."+id+"."+d.getShowWords(),Join(L("diary"),sc && id!="empty"?PageName(sc):""));
            v.Help=choosing?"helpPick":"helpNotes";
            v.CanNameGroups=!choosing;
            v.Description=L("ad.diary");
            v.Back=delegate{d.hide();};
            if(choosing)v.Message=L("pickClue");
            var browser=Part<BrowserController>("Browser");
            bool searching=browser && browser.isVisible() && On("SearchScreen") && (main.winManager.getForegroundApp() as BrowserController)==browser;
            if(searching && !choosing)SearchTerms(v,browser);
            if(sc && On(pg)) {
                var stamp=Child(pg,"pendingText");
                string state="";
                if(!string.IsNullOrEmpty(sc.diaryState) && On(stamp) && stamp.transform.localPosition.sqrMagnitude<1000000f) {
                    string printed=Label(stamp,"pendingText");
                    if(printed!="") {
                        state=L("pageStamp",printed);
                        v.Message=Join(v.Message,state);
                        var ink=Part<SpriteRenderer>(Child(stamp,"pendingContainer"));
                        bool red=ink && ink.enabled && ink.color.r>ink.color.g*1.5f && ink.color.r>ink.color.b*1.5f;
                        v.Description=Join(v.Description,L(red?"ad.redStamp":"ad.pageStamp"));
                    }
                }
                var groups=Associations(sc,pg);
                var choices=pg.GetComponentsInChildren<keywordInterfaceDiary>();
                if(choices.Length>0) {
                    var q=new View("hypothesis."+id,L("chooseTitle"));
                    q.Help="helpCircle";
                    q.Back=delegate{d.closeOpenQuestion();};
                    foreach(var option in choices) {
                        if(!Controls.Enabled(option))continue;
                        string text=TextOf(option.gameObject);
                        Button(q,option,"choice."+option.id,text!=""?text:Clean(option.text));
                    }
                    if(q.Rows.Count>0) {
                        q.Add("cancel",L("cancel"),q.Back);
                        return q;
                    }
                }
                foreach(var selector in pg.GetComponentsInChildren<keywordInterfaceDiaryShow>()) {
                    if(!Controls.Enabled(selector))continue;
                    string tag=selector.transform.parent.name.Replace("Selector","");
                    string group;
                    if(!groups.TryGetValue(tag,out group))group=L("circle",v.Rows.Count+1);
                    var words=new List<string>();
                    foreach(var item in pg.GetComponentsInChildren<keywordInterface>()) {
                        string g;
                        if(item.id!=null && groups.TryGetValue(item.id,out g) && g==group)words.Add(NoteLabel(item));
                    }
                    v.Group=L("circles");
                    Button(v,selector,"circle."+tag,Join(group,L("chooseTitle"))).More(string.Join(", ",words.ToArray()),L("helpCircle"));
                }
                v.Group=L("savedClues");
                var items=pg.GetComponentsInChildren<keywordInterface>();
                foreach(var kw in items) {
                    if(kw.sc!=sc || kw.id==null || kw.id=="close" || !kw.gameObject.activeInHierarchy)continue;
                    string text=NoteLabel(kw);
                    if(text=="")continue;
                    string group;
                    groups.TryGetValue(kw.id,out group);
                    string role=kw.isImage?L("videoNote"):kw.isMain?L("mainClue"):"";
                    var r=v.Add("clue."+kw.id,Join(text,kw.isImage?"":role,group),delegate{
                        if(kw.imEnabled && Controls.Enabled(kw) && kw.sc==d.getActiveStory())kw.click();
                        else Say(L("unavailable"));
                    }).At(kw).Lock(!kw.imEnabled || !Controls.Enabled(kw));
                    if(r.Disabled)r.More(state);
                    else r.More(choosing?L("pickClue"):kw.isImage?L("playVideo"):L("useSearch"));
                    if(kw.isImage)r.More(ClipPicture(sc,sc.getRecordedVideo()));
                }
                v.Group=L("contacts");
                foreach(var action in pg.GetComponentsInChildren<KeywordActionInterface>()) {
                    var item=action.keyword;
                    if(!item || choosing)continue;
                    string k=Controls.Field<string>(action,"type");
                    string label=Join(L(k=="phone"?"phoneAction":k=="chat"?"chatAction":"useItem"),NoteLabel(item));
                    v.Add("contact."+item.id,label,delegate{action.click();}).At(action).Lock(!Controls.Enabled(action));
                }
                foreach(var remove in pg.GetComponentsInChildren<keywordRemoveInterface>()) {
                    if(!remove.keyword || choosing)continue;
                    string label=Join(L("undoGroup"),NoteLabel(remove.keyword));
                    v.Add("erase."+remove.keyword.id,label,delegate{
                        Ask(label,delegate{Click(remove);});
                    }).At(remove).Lock(!Controls.Enabled(remove));
                }
            }
            v.Group=L("tabs");
            foreach(var tab in d.GetComponentsInChildren<diaryTabBtn>()) {
                if(!Controls.Enabled(tab))continue;
                if(tab.type=="index")Button(v,tab,"index",L("index"));
                else if(tab.sc) {
                    var renderer=tab.GetComponent<SpriteRenderer>();
                    var image=renderer && renderer.enabled?renderer.sprite:null;
                    // Pending and complete use the same tab. Only the
                    // stamp on the selected page distinguishes them.
                    string mark=image && (image==tab.close || image==tab.closeSelected)?L("signalLost"):
                        image && (image==tab.wait || image==tab.waitSelected)?L("markedTab"):"";
                    Button(v,tab,"tab"+tab.sc.getStoryNumber(),Join(PageName(tab.sc),mark,sc==tab.sc?L("selectedTab"):""));
                }
            }
            foreach(var entry in d.GetComponentsInChildren<DiaryInterfaceIndexItem>()) {
                if(entry.sc)Button(v,entry,"page"+entry.sc.getStoryNumber(),PageName(entry.sc));
            }
            if(choosing) {
                var ready=v.Rows.Find(delegate(Row r){return (r.Id.StartsWith("clue.") || r.Id.StartsWith("tab") || r.Id.StartsWith("page")) && !r.Disabled;});
                if(ready!=null)v.Preferred=ready.Id;
                else v.Message=d.getShowWords()=="address"?L("noAddress"):L("noMatches");
            } else if(v.Rows.Count==0)v.Message=L("emptyBook");
            if(choosing && ConversationPicker(v))return v;
            if(!choosing)Notifications(v);
            v.Group=L("diary");
            v.Add("back",L("close"),v.Back);
            return v;
        }
        bool ConversationPicker(View v) {
            var talk=Conversation();
            if(talk==null) {
                var app=Part<ChatController>("Chat");
                if(app && app.getCurrenChat() && app.getCurrenChat().checkActive())talk=Chat(app);
            }
            if(talk==null)return false;
            v.Help="helpPromptBook";
            v.ClueKeys=talk.ClueKeys;
            v.Group=L("replies");
            foreach(var r in talk.Rows) {
                if(r.Id.StartsWith("reply") && r.Id!="replyBook" || r.Id=="endChat" || r.Id.StartsWith("link"))
                    v.Rows.Add(r);
            }
            var generic=v.Find("reply");
            if(v.Preferred=="" && generic!=null)v.Message=L("noClueReply");
            if(talk.Choice) {
                v.Choice=true;
                v.Seconds=talk.Seconds;
                v.Message=Join(v.Message,options.Hold?L("frozenReply"):L("timedReply"));
                var ready=v.Rows.Find(delegate(Row r){return (r.Id.StartsWith("clue.") || r.Id.StartsWith("reply")) && !r.Disabled;});
                if(ready!=null)v.Urgent=v.Preferred=ready.Id;
            }
            if(generic!=null)v.Back=delegate{Ask(generic.Label,generic.Do);};
            else v.Back=delegate{Say(L("helpPromptBook"));};
            return true;
        }
        static string SearchTerm(keywordInterface keyword) {
            if(!keyword)return "";
            string text=keyword.id=="time"?Clean(keyword.text):GameWord(keyword.textId);
            return text!=""?text:NoteLabel(keyword);
        }
        static void NewSearch(BrowserController browser) {
            browser.openSearchScreen();
            browser.restartSearch();
        }
        void SearchTerms(View v,BrowserController b) {
            if(!On("SearchScreen"))return;
            v.Group=L("search");
            var search=Part<searchButtonInterface>("searchButtonSearch");
            // The displayed term can be a transient mouse preview, or be
            // left over from an unsuccessful search. Only read chosen terms.
            var first=Controls.Field<keywordInterface>(b,"term1kw");
            var second=Controls.Field<keywordInterface>(b,"term2kw");
            string terms=SearchTerm(first);
            if(first && second)terms=L("queryPair",terms,SearchTerm(second));
            string error=Label("searchButtonTermNoResults");
            if(error!="")v.Message=error;
            else if(terms!="")v.Message=L("query",terms);
            if(search && On(search.gameObject) && first) {
                Button(v,search,"search",Join(L("search"),terms)).Lock(!Controls.Enabled(search)).More(L("helpQuery"));
                Button(v,Part<searchButtonInterface>("searchButtonRemoveTerms"),"reset",L("clearQuery"));
            }
            if(error!="")v.Add("restart",L("newQuery"),delegate{NewSearch(b);});
        }
    }
}
