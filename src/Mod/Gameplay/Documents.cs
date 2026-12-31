using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string Illustration(string prefix,GameObject image) {
            if(!On(image))return "";
            var sprite=image.GetComponent<SpriteRenderer>();
            var renderer=image.GetComponent<Renderer>();
            if(!renderer || !renderer.enabled)return "";
            Texture texture=sprite && sprite.sprite?sprite.sprite.texture:renderer.sharedMaterial?renderer.sharedMaterial.mainTexture:null;
            if(!texture)return "";
            string name=texture.name;
            if(name=="Eco3" && Resources.Load("newspapper/redfred/all/eco3",typeof(Texture2D))==texture)name+=".redFred";
            if(name=="Edificio" && Resources.Load("newspapper/elevatorcrusoe/edificio/edificio",typeof(Texture2D))==texture)name+=".tower";
            if((name=="Fotomanipulada" || name=="FotoSINMANIPULAR" || name=="MAPA1" || name=="MAPA2") &&
               Resources.Load("newspapper/strike/meta news/"+name.ToLowerInvariant(),typeof(Texture2D))==texture)name+=".strike";
            if(name=="H 20 - 01 -  Abuelita paliza" &&
               Resources.Load("newspapper/noticias/h 20 - 01 -  abuelita paliza",typeof(Texture2D))==texture)name+=".antlers";
            string key=prefix+"."+name;
            if(Words.Has(key))return L(key);
            key="image."+name;
            return Words.Has(key)?L(key):"";
        }
        View Paper(newspapperColliderController news) {
            var v=new View("news",Join(Label("newspappetTitle"),Label("newspapperInnerDay")));
            if(v.Title=="")v.Title=L("news");
            v.Description=L("ad.news");
            v.Help="helpNews";
            v.Back=delegate{news.hide();};
            v.Group=L("headlines");
            for(int i=1;i<=4;i++) {
                string p="newspapperNew"+i;
                string heading=Label(p+"Title");
                string story=Label(p+"Subtitle");
                string pic=Illustration("newsArt",Get(p+"Image"));
                string article=Join(heading,story,pic);
                if(article=="")continue;
                v.Add("article"+i,heading==""?story:heading,delegate{
                    if(pic!="")lastPicture=pic;
                    ReadPage(story+"\n"+pic,false);
                }).More(story,pic);
                v.Note(article);
            }
            v.Group=L("clues");
            Links(v,Get("Newspapper"));
            v.Group=L("news");
            v.Add("back",L("close"),v.Back);
            return v;
        }
        View Planner(CalendarController app) {
            var v=new View("calendar",Label(app.gameObject,"appName"));
            v.Description=L("ad.calendar");
            int current=main.day+1;
            int first=Schedule.FirstDay(current,main.hour,Label("calendarDay2text"));
            if(first<current)v.Message=L("calendarNight",first,current);
            for(int i=1;i<=5;i++) {
                string name="calendarDay"+i;
                string header=Label(name+"text");
                var items=new List<string>();
                var content=Get(name+"content");
                if(content)foreach(Transform child in content.transform) {
                    var s=TextOf(child.gameObject);
                    if(s!="")items.Add(Words.Price(s));
                }
                string date=i==1?L("day",first):L("day",header);
                if(first+i-1==current)date=Join(Label("calendarDay1text"),date);
                string title=Join(date,items.Count==0?L("nothingDue"):Join(items.ToArray()));
                // Remember the date across the morning report as the
                // columns slide one place to the left.
                v.Read("day"+(first+i-1),title).More(items.ToArray());
                v.Note(title);
            }
            string legend=Label("calendarTextToday (1)");
            if(legend!="")v.Read("legend",legend).More(legend);
            return v;
        }
        View Ledger(BankController app) {
            var v=new View("bank",Label(app.gameObject,"appName"));
            var data=Controls.Field<UnityScript.Lang.Array>(app,"moneyMovement");
            
            v.Description=L("ad.bank");
            v.Read("balance",L("balance",main.money));
            if(data!=null)for(int i=data.length-1;i>=0;i--){
                var x=data[i] as Hashtable;
                if(x==null)continue;
                string concept=GameWord(x["concept"]);
                string amount=Join(L("day",x["date"]),concept,Words.Currency(x["quantity"]));
                v.Read("entry"+i,amount).More(x["total"]!=null?L("balance",x["total"]):"");
                v.Note(amount);
            }
            if(data==null || data.length==0)v.Read("none",L("noTransactions"));
            return v;
        }
        static string DisplayPage(GameObject g,bool amounts=false) {
            if(!On(g))return "";
            var t=Part<TMP_Text>(g);
            if(!t)return Words.Document(TextOf(g),amounts);
            if(!t.enabled)return "";
            string raw=Rendered(t);
            var info=t.textInfo;
            if(info==null || info.characterCount==0)return Words.Document(raw,amounts);
            int first=0,last=info.characterCount-1;
            if(info.pageCount>1) {
                int n=t.pageToDisplay-1;
                if(n<0 || n>=info.pageCount || n>=info.pageInfo.Length)return "";
                first=info.pageInfo[n].firstCharacterIndex;
                last=Math.Min(info.pageInfo[n].lastCharacterIndex,last);
            }
            if(raw.IndexOf("<s>",StringComparison.OrdinalIgnoreCase)>=0 ||
               raw.IndexOf("<color=red>",StringComparison.OrdinalIgnoreCase)>=0) {
                var doc=new Words.StyledDocument();
                for(int i=first;i<=last;i++) {
                    var c=info.characterInfo[i];
                    bool crossed=(c.style & FontStyles.Strikethrough)!=0;
                    doc.Add(c.character,crossed,c.color.r>=200 && c.color.g<55 && c.color.b<55);
                }
                return doc.Finish(amounts);
            }
            return Words.Document(info.pageCount>1?PageCharacters(t,first,last):raw,amounts);
        }
        static string MailField(Hashtable data,string key,GameObject field) {
            string text=ReadMailField(data,key,field);
            return key=="subject"?Words.OfferLetter(data["mailId"] as string,text):text;
        }
        static string ReadMailField(Hashtable data,string key,GameObject field) {
            string shown=TextOf(field);
            if(shown!="" && !shown.EndsWith("…") && !shown.EndsWith("...") && !shown.EndsWith("□"))return shown;
            var controller=Part<TextController>(field);
            if(controller && On(field)) {
                string full=Words.MailLabel(shown,controller.cleanText);
                if(full!=shown)return full;
            }
            string longer=GameWord(data[key]);
            if(!longer.Contains("%"))return Words.MailLabel(shown,longer);
            return shown;
        }
        static bool Received(EmailController app,Hashtable mail) {
            if(mail==null || !object.Equals(mail["opened"],true))return false;
            var list=Controls.Field<UnityScript.Lang.Array>(app,"receivedMails");
            for(int i=0;list!=null && i<list.length;i++)if(ReferenceEquals(mail,list[i]))return true;
            return false;
        }
        // The game reuses eight display objects, newest message first.
        // Native scrolling can expire an entry, so look up the object again
        // after each step. A subject or a list slot is not an identity.
        static int MailPosition(UnityScript.Lang.Array list,Hashtable mail) {
            if(list!=null)for(int i=list.length-1;i>=0;i--)
                if(ReferenceEquals(mail,list[i]))return list.length-i;
            return 0;
        }
        static string RevealMail(EmailController app,UnityScript.Lang.Array list,Hashtable mail) {
            if(mail==null || list==null)return "";
            int limit=list.length;
            while(limit-- > 0) {
                int position=MailPosition(list,mail);
                if(position==0)break;
                int offset=Controls.Field<int>(app,"emailListOffset");
                if(position>offset && position<=offset+8)return "mail"+position;
                app.moveScroll(position<=offset?"up":"down");
                if(offset==Controls.Field<int>(app,"emailListOffset"))break;
            }
            return "";
        }
        void BackToInbox(EmailController app,Hashtable mail) {
            app.showIncoming();
            request=RevealMail(app,Controls.Field<UnityScript.Lang.Array>(app,"receivedMails"),mail);
        }
        bool ResumeLetter(View v,bariconInterface icon,EmailController app,string label) {
            // Opening mail through the taskbar always shows the inbox.
            // Keep only an already opened letter that is still in that inbox.
            if(!On("emailOpen") || On("emailRemove") || On("emailReply") || On("emailReplyCallback"))return false;
            var data=Controls.Field<Hashtable>(app,"openedMail");
            var text=Part<TMP_Text>("emailOpenText");
            if(!text || !Received(app,data))return false;
            int num=Math.Max(1,text.pageToDisplay);
            int count=text.textInfo==null?1:Math.Max(1,text.textInfo.pageCount);
            string subject=MailField(data,"subject",Get("emailOpenSubject"));
            string hint=Join(L("resumeLetter"),count>1?L("pageOf",num,count):"");
            v.Add("appEmail",Join(label,hint),delegate{
                if(!Controls.Enabled(icon) || !app || !On("emailOpen") ||
                   Controls.Field<Hashtable>(app,"openedMail")!=data || !Received(app,data)){Say(L("gone"));return;}
                Click(icon);
                if(!app.isVisible() || (main.winManager.getForegroundApp() as AppController)!=app || !Received(app,data))return;
                app.openMail(data);
                var next=Part<scrollControllerInterface>("emailRemoveScrollDown");
                for(int i=1;i<Math.Min(num,count) && next && text && text.pageToDisplay==i;i++)next.move();
                request="read";
            }).At(icon).BoundTo(data).More(subject,L("resumeLetterHelp"));
            return true;
        }
        View Mail(EmailController app) {
            if(On("emailReplyCallback")) {
                var g=Get("emailReplyCallback");
                return SingleMessage("mailDone",L("app.Email"),Label(g,"emailReplyText"),Part<replyEmailButtonInterface>(Child(g,"emailReplyClose")));
            }
            if(On("emailRemove")) {
                var v=new View("removeMail",L("removeMail"));
                v.Preferred="cancel";
                v.Message=Label("emailRemoveText");
                var cancel=Part<removeEmailButtonInterface>("emailRemoveCancel");
                v.Back=delegate{if(Controls.Enabled(cancel))Click(cancel);else app.hideRemove();request="remove";};
                v.Add("cancel",L("cancel"),v.Back);
                Button(v,Part<removeEmailButtonInterface>("emailRemoveOk"),"remove",L("removeMail"));
                return v;
            }
            if(On("emailReply")) {
                var g=Get("emailReply");
                var v=new View("replyMail",L("reply"));
                var selected=Controls.Field<keywordInterface>(app,"preselectedMissionWord");
                v.Message=Join(Label(g,"emailReplyText"),selected?NoteLabel(selected):"");
                var close=Part<replyEmailButtonInterface>(Child(g,"emailReplyClose"));
                var cancel=Part<replyEmailButtonInterface>(Child(g,"emailReplyCancel"));
                v.Preferred=Controls.Enabled(cancel)?"cancel":"close";
                v.Back=delegate{Click(Controls.Enabled(cancel)?cancel:close);};
                Button(v,close,"close",L("close"));
                Button(v,cancel,"cancel",L("cancel"));
                Button(v,Part<replyEmailButtonInterface>(Child(g,"emailReplyOk")),"send",L("send"));
                return v;
            }
            if(On("emailOpen"))return Letter(app);
            var inbox=new View("inbox",L("inbox"));
            inbox.Help="helpInbox";
            inbox.Description=L("ad.inbox");
            int offset=Controls.Field<int>(app,"emailListOffset");
            var list=Controls.Field<UnityScript.Lang.Array>(app,"receivedMails");
            if(list!=null && request=="firstUnread") {
                for(int i=list.length-1;i>=0;i--) {
                    var message=list[i] as Hashtable;
                    if(message==null || Convert.ToBoolean(message["opened"]))continue;
                    request=RevealMail(app,list,message);
                    break;
                }
            } else if(list!=null && request=="" && overlay=="") {
                // While Help is open the covered view keeps the original
                // offset. Follow all arrivals together when Help closes.
                var prior=covered??view;
                if(prior!=null && prior.Id=="inbox" && prior.InboxOffset==offset && list.length>prior.InboxSize) {
                    string saved;
                    if(positions.TryGetValue("inbox",out saved) && saved.StartsWith("mail")) {
                        var old=prior.Find(saved);
                        if(old!=null)RevealMail(app,list,old.Entry as Hashtable);
                    }
                }
            }
            offset=Controls.Field<int>(app,"emailListOffset");
            int count=list==null?0:list.length;
            inbox.InboxSize=count;
            inbox.InboxOffset=offset;
            inbox.Group=L("inbox");
            for(int i=1;i<=8;i++) {
                var item=Part<emailClick>("tplemailListEntry"+i);
                if(!Controls.Enabled(item) || item.mailData==null)continue;
                var data=item.mailData;
                string name=MailField(data,"email",Child(item.gameObject,"emailListEntryFrom"));
                string subject=MailField(data,"subject",Child(item.gameObject,"emailListEntrySubject"));
                // populateList writes the new deadline before TMP rebuilds
                // its mesh. Never read a previous occupant's deadline.
                var date=Part<TMP_Text>(Child(item.gameObject,"emailListEntryDate"));
                string time=date && date.enabled && On(date.gameObject)?Clean(date.text):"";
                bool read=Convert.ToBoolean(data["opened"]);
                if(!read && request=="firstUnread")request="mail"+(i+offset);
                int days;
                time=int.TryParse(time,out days)?L("mailTime",days):time=="-"?"":time;
                string status=data["reply"]==null?"":Convert.ToBoolean(data["responded"])?L("mailReplied"):L("mailOpen");
                string title=Join(read?L("seen"):L("newMail"),status,subject,name,time);
                inbox.Add("mail"+(i+offset),title,delegate{
                    if(item.mailData!=data || !Controls.Enabled(item)){Say(L("gone"));return;}
                    main.@object.playSound("clickSound");item.open();
                }).At(item).BoundTo(data).More(subject,name,time);
            }
            if(inbox.Rows.Count==0)inbox.Message=L("inboxEmpty");
            if(offset>0)inbox.Add("newer",L("newer"),delegate{app.moveScroll("up");request="mail"+offset;});
            if(offset+8<count)inbox.Add("older",L("older"),delegate{app.moveScroll("down");request="mail"+(offset+9);});
            return inbox;
        }
        View Letter(EmailController app) {
            var g=Get("emailOpen");
            var subjectField=Child(g,"emailOpenSubject");
            var senderField=Child(g,"emailOpenFrom");
            var data=Controls.Field<Hashtable>(app,"openedMail");
            string sender=data!=null?MailField(data,"email",senderField):TextOf(senderField);
            string subject=data!=null?MailField(data,"subject",subjectField):TextOf(subjectField);
            var content=Child(g,"emailOpenText");
            var text=Part<TMP_Text>(content);
            string body=DisplayPage(content,true);
            if(data!=null)body=Words.OfferLetter(data["mailId"] as string,body);
            int count=text && text.textInfo!=null?Math.Max(1,text.textInfo.pageCount):1;
            int num=text?Math.Max(1,text.pageToDisplay):1;
            // The club explains some tools with the mouse. The keys follow
            // the last page, and stay out of the text the game wrote.
            string keys=data!=null && body!="" && num==count && options.Hints?Words.MailKeys(data["mailId"] as string):"";
            if(keys!="")body+="\n"+keys;
            var v=new View("letter."+num,Join(subject,sender));
            v.Back=delegate{BackToInbox(app,data);};
            v.Help="helpLetter";
            v.Message=Join(count>1?L("pageOf",num,count):"",Label("emailOpenRespondedText"));
            v.Reading=body;
            v.Group=L("letter");
            if(count>1) {
                if(num<count)v.Add("next",L("next"),delegate{Part<scrollControllerInterface>("emailRemoveScrollDown").move();});
                if(num>1)v.Add("prev",L("previous"),delegate{Part<scrollControllerInterface>("emailRemoveScrollUp").move();});
            }
            v.Preferred=num<count?"next":num>1?"prev":"read";
            v.Add("read",L("readBody"),delegate{ReadPage(body,false);}).More(body);
            v.Group=L("clues");Links(v,g);
            v.Group=L("letterActions");
            Button(v,Part<mailresponseButton>("emailResponseButton"),"reply",L("reply"));
            Button(v,Part<mailresponseButton>("emailRemoveButton"),"remove",L("removeMail"));
            v.Add("back",L("inbox"),v.Back);
            return v;
        }
    }
}
