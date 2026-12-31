using System;
using UnityEngine;
using System.Collections.Generic;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string ChatName(chatSelectorInterface s) {
            return s?Label(s.gameObject,"tplchatSelectorName"):"";
        }
        static bool Online(chatSelectorInterface s) {
            var spr=Part<SpriteRenderer>(Child(s.gameObject,"tplchatSelectorStatus"));
            return spr && spr.sprite && spr.sprite==s.available;
        }
        static bool CanContact(chatSelectorInterface s) {
            if(!s || !s.actionClick || !Online(s))return false;
            var word=s.actionClick.keyword;
            // A selector can exist before its notebook entry is filled in.
            // A circle label has a removal callback, never a contact action.
            return word && word.sc && word.sc==s.sc && string.IsNullOrEmpty(word.relatedCircle);
        }
        View Chat(ChatController app) {
            var c=app.getCurrenChat();
            bool busy=c && c.checkActive();
            var selectors=app.GetComponentsInChildren<chatSelectorInterface>();
            if(!busy)foreach(var x in app.GetComponentsInChildren<ChatConversation>())
                if(Mathf.Abs(x.transform.localPosition.x)<1f){c=x;break;}
            var active=Array.Find(selectors,delegate(chatSelectorInterface s){return c && s.chatGameObject==c.gameObject;});
            string who=ChatName(active);
            string id=(busy?"chat.live.":"chat.review.")+(c?c.GetInstanceID():0);
            var v=new View(id,Join(L("app.Chat"),busy?who:""));
            v.Help="helpChat";
            string photo=active?Illustration("image",Child(active.gameObject,"tplchatSelectorImage")):"";
            v.Description=photo!=""?photo:L("ad.chat");
            string me=Illustration("image",Get("chatMyImage4"));
            if(me!="")v.Note(Join(L("me"),me));
            if(c) {
                var g=c.gameObject;
                var text=Child(g,"chatTextContainer");
                if(busy) {
                    v.Group=L("replies");
                    int num=0;
                    var responses=Child(g,"chatResponsesContainer");
                    if(On(responses))foreach(var opt in responses.GetComponentsInChildren<chatOptionClick>()) {
                        string choice=TextOf(opt.gameObject);
                        if(choice=="")continue;
                        v.Add("reply"+(++num),choice,delegate{
                            if(Controls.Enabled(opt) && choice==TextOf(opt.gameObject))opt.choose();else Say(L("gone"));
                        }).At(opt).Lock(!Controls.Enabled(opt) || !Controls.Field<bool>(opt,"clickable"));
                    }
                    var generic=Part<chatGenericResponse>(Child(g,"chatGenericResponse"));
                    if(Controls.Enabled(generic) && TextOf(generic.gameObject)!="")
                        v.Add("reply",TextOf(generic.gameObject),delegate{c.chooseDefault();}).At(generic);
                    // Keyword choices open through the notebook callback.
                    // The retail chatSelectKeyword button only logs a click.
                    var end=Part<chatEndConversation>(Child(g,"chatEndConversation"));
                    if(Controls.Enabled(end))Button(v,end,"endChat",L("endChat"));
                    if(v.Rows.Count>0 && string.IsNullOrEmpty(Controls.Field<string>(c,"status")))
                        Decide(v,c,Controls.Field<float>(c,"selectTime")-Controls.Field<float>(c,"lastSelect"));
                    else if(On("chatSkipText"))v.Add("skip",L("skipLine"),delegate{c.skipText();});
                    else if(v.Rows.Count==0)v.Read("waiting",L("waitLine"));
                }
                v.Group=L("dialogue");
                string latest="";
                var logLines=new List<string>();
                var ids=new List<int>();
                if(On(text))foreach(Transform child in text.transform) {
                    var item=Child(child.gameObject,"chatText");
                    string line=TextOf(item);
                    if(line=="")continue;
                    var span=Part<TextController>(item);
                    if(span && span.isBreakLine && logLines.Count>0) {
                        logLines[logLines.Count-1]+=" "+line;
                    } else {
                        ids.Add(item.GetInstanceID());
                        logLines.Add(Join(child.name.Contains("TextMe")?L("me"):who,line));
                    }
                }
                for(int i=0;i<logLines.Count;i++) {
                    latest=logLines[i];
                    v.Read("turn"+ids[i],latest).More(latest);
                    if(i+1<logLines.Count || !busy)v.Note(latest);
                }
                string info=Join(Label(g,"chatTextUnavailable"),Label(g,"chatTextSending"));
                if(info!="")v.Read("state",info).More(info);
                if(busy)v.Message=Join(latest,info,v.Message);
                v.Group=L("clues");
                Links(v,text);
            }
            if(!busy) {
                v.Group=L("contacts");
                foreach(var s in selectors) {
                    if(!s.chatGameObject)continue;
                    string handle=ChatName(s);
                    var contact=v.Add("person"+s.GetInstanceID(),Join(handle,L(Online(s)?"online":"offline")),delegate{
                        app.showChat(s.chatGameObject);
                    }).At(s).More(Illustration("image",Child(s.gameObject,"tplchatSelectorImage")));
                    // Enter review on the selected contact and its availability,
                    // not the oldest line still on screen from the previous call.
                    if(active==s || v.Preferred=="")v.Preferred=contact.Id;
                    if(s.actionClick)v.Add("start"+s.GetInstanceID(),Join(L("chatAction"),handle),delegate{
                        if(CanContact(s))s.startChat();else Say(L("unavailable"));
                    }).At(s).Lock(!CanContact(s));
                }
                Passage(v,"footer",Label("chatAngle"));
                if(selectors.Length==0)v.Message=L("noContacts");
            }
            return v;
        }
    }
}
