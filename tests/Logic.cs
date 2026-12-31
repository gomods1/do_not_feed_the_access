// Production words, scheduler, rows and review buffers. Only Unity, time and speech are fakes.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
    public class Behaviour {}
    public static class PlayerPrefs {
        public static string Lang="en";
        public static string GetString(string key,string def){return Lang;}
    }
    public static class Time {public static float realtimeSinceStartup;}
    public static class Mathf {public static float Clamp(float f,float lo,float hi){return Math.Max(lo,Math.Min(hi,f));}}
}
namespace DoNotFeedTheAccess {
    internal static class Speech {
        internal static List<string> spoken=new List<string>();
        internal static void Say(string s){spoken.Add(s);}
    }
    internal static class Log {
        internal static string Dir;
        internal static void Info(string s){if(s.Contains("Invalid")||s.Contains("Missing"))throw new Exception(s);}
        internal static void Append(string file,string s){}
    }
    internal class ActionCue {
        internal string Key;internal int Rank;
        internal string Text {get{return Words.Get(Key);}}
    }
    public sealed partial class Access {
        sealed class Config {public float Rate=20f; public int Pictures=2,LedStyle=2; public bool ActionSpeech=true,Alerts=true,Pinned=true;}
        static bool HasAction(View v,string key) {return v!=null && v.Motion.Exists(delegate(ActionCue x){return x.Key==key;});}
        readonly Config options=new Config();
        string overlay="";
        View view;
        Row row;
        int n;
        void Is(object expected,object actual) {
            n++;
            if(!object.Equals(expected,actual))throw new Exception("Test "+n+" expected ["+expected+"] got ["+actual+"]");
        }
        void PreferenceCases() {
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"prefs-"+Guid.NewGuid().ToString("N"));
            string path=Path.Combine(dir,"preferences.txt");
            Directory.CreateDirectory(dir);
            try {
                var p=new Preferences();
                p.Read(path);
                Is(false,p.Hold);Is(true,p.Braille);Is(6,p.Volume);Is(19,p.Rate);
                p.Save(path);
                Is(true,p.Whole);Is(true,p.Pinned);Is(true,p.Angles);Is(2,p.LedStyle);Is(17,File.ReadAllLines(path).Length);
                File.WriteAllLines(path,new[]{"volume=12","pictures=-2","rate = 3","ledStyle=4","relay=12","pulse=-2","paper=4",
                    "hold=3","hints=garbage","focus=0","status=0","braille=0","braille=-1","other=1","conversation=0",
                    "actions=0","broken","=8","volume=99999999999","volume=3=1"});
                p.Read(path);
                Is(10,p.Volume);Is(0,p.Pictures);Is(8,p.Rate);Is(2,p.LedStyle);
                Is(10,p.Mix[0]);Is(4,p.Mix[1]);Is(0,p.Mix[2]);Is(false,p.Hold);
                Is(true,p.Hints);Is(false,p.Braille);Is(false,p.Show);Is(false,p.Alerts);
                Is(false,p.SpeechBubbles);Is(false,p.ActionSpeech);
                p.Whole=false;p.Pinned=false;p.Angles=false;p.Hold=true;p.Rate=50;p.Hints=false;p.Save(path);
                var copy=new Preferences();
                copy.Read(path);
                Is(true,copy.Hold);Is(50,copy.Rate);Is(4,copy.Mix[1]);Is(false,copy.Braille);
                Is(false,copy.Whole);Is(false,copy.Pinned);Is(false,copy.Angles);Is(false,copy.Hints);Is(false,copy.Show);Is(false,copy.Alerts);
                Is(false,copy.SpeechBubbles);Is(false,copy.ActionSpeech);
                copy.StepRate(-1);Is(49,copy.Rate);copy.StepRate(1);Is(50,copy.Rate);
                copy.StepRate(1);Is(60,copy.Rate);copy.StepRate(-1);Is(50,copy.Rate);
                for(int i=0;i<40;i++)copy.StepRate(1);
                Is(200,copy.Rate);copy.Save(path);copy.Read(path);Is(200,copy.Rate);
                for(int i=0;i<90;i++)copy.StepRate(-1);
                Is(8,copy.Rate);copy.Rate=50;copy.Save(path);
                string last=File.ReadAllText(path);
                copy.Hold=false;
                bool refused=false;
                using(var guard=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)) {
                    try {copy.Save(path);}catch(IOException){refused=true;}
                }
                Is(true,refused);Is(last,File.ReadAllText(path));
                Is(1,Directory.GetFiles(dir).Length);
            } finally {
                File.Delete(path);
                Directory.Delete(dir);
            }
        }
        void TextCases() {
            Is("good",Clean("<color=#bb3c40><size=25><B>good</B></size></color>"));
            Is("a b c d",Clean("a<br>b<BR />c<space=26px>d"));
            Is("word go",Clean("<link=\"item3\"><i>word</i></link> <#80ff33>go</color>"));
            Is("A & B",Clean("\u00a0A &amp;\u200b B\n"));
            Is("",Clean(null));
            Is("a b c d",Clean(" a   b\u00a0c\td  "));
            Is("a b",Clean("a %s{22}message_id~\\nb"));
            Is("r&s",Clean("r\u00ad&amp;\u200bs"));
            Is(0,Words.Lines(null).Length);
            for(int i=0;i<600;i++)Is("Text "+i,Words.Lines("Text "+i)[0]);
            Is(2,Words.Lines(new string('f',900)+". Ok").Length);
            Is("x < 5",Clean("x < 5"));
            Is("Casera o Vecino de arriba",Clean("<i><Casera> o <Vecino de arriba></i>"));
            Is("Salón, Cocina y ERROR_287.",Clean("<Salón>, <Cocina> y <ERROR_287>."));
            Is("Landlady, Upstairs neighbor",Clean("<Landlady>, <Upstairs neighbor>"));
            Is("Хозяйку, кухня, ОШИБКА_287",Clean("<Хозяйку>, <кухня>, <ОШИБКА_287>"));
            Is("房东太太 错误_287",Clean("<房东太太> <错误_287>"));
            Is("Vermieterin, Küche",Clean("<Vermieterin>, <Küche>"));
            Is("집주인, 부엌",Clean("<집주인>, <부엌>"));
            Is("yes! and now? end.",Join("yes!","and now?","end."));
            Is("One. Two",Join("One",null,"Two"));
            PlayerPrefs.Lang="ch";
            Is(true,Words.Sync());
            Is("帮助。按回车键。确认？返回",Join("帮助","按回车键。","确认？","返回"));
            Is(2,Words.Lines(Join("新闻","第2天")).Length);
            PlayerPrefs.Lang="ko";
            Is(true,Words.Sync());
            Is("한국어",L("languageName"));
            Is("2일 차, 03시 07분",L("time",2,3,7));
            Is("마이너스 90달러 (오후)",Words.Price("-$90 (오후)"));
            Is("14달러",Words.Price("14$"));
            Is("마이너스 18달러",Words.Currency(-18));
            PlayerPrefs.Lang="unknown";
            Is(true,Words.Sync());
            Is("en",Words.Language);
            Is("1 dollar",Words.Price("$1"));
            Is("Price 2.50 dollars",Words.Price("Price 2.50 $"));
            Is("9/9",Words.Price("9/9"));
            Is("Minus 50 dollars. 100 dollars",Words.Price("−50$. $100"));
            Is("Untouched $",Words.Price("Untouched $"));
            string note=Words.Document(" <b>Heading</b>:\r\n\nA <i>different</i> line<br>12$\\nEnd.",true);
            Is("Heading:\nA different line\n12 dollars\nEnd.",note);
            Is(4,Words.Lines(note).Length);
            Is("12$\nNext",Words.Document("12$<br />Next"));
            Is("12 dollars\n3",Words.Document("12$\n3",true));
            Is("4\n$ 9",Words.Document("4\r\n$ 9"));
            Is("4\n9 dollars",Words.Document("4\r\n$ 9",true));
            Is("By Лев",Words.Byline("By □□□","By Лев"));
            Is("By 李",Words.Byline("By □","By 李"));
            Is("By □□□",Words.Byline("By □□□","By abc"));
            Is("By □□□",Words.Byline("By □□□","At Лев"));
            Is("By □□□",Words.Byline("By □□□","By Лев!"));
            Is("By □□□",Words.Byline("By □□□",null));
            Is("By □□□",Words.Byline("By □□□","By 125"));
            Is("林间邮局",Words.MailLabel("林间□","林间邮局"));
            Is("Prices 50% off",Words.MailLabel("Prices…","Prices 50% off"));
            Is("Club 14",Words.MailLabel("Club...","Club 14"));
            Is("Club...",Words.MailLabel("Club...","Club {%amount}"));
            Is("Club...",Words.MailLabel("Club...","Different"));
            Is("Same",Words.MailLabel("Same","Same thing"));
            Is("Club□",Words.MailLabel("Club□","Club□"));
            string pair=L("twoForOne");
            Is(pair,Words.FoodOffer("2x1",""));
            Is(L("discountOff",33),Words.FoodOffer("33","-33%"));
            Is(L("discountOff",50),Words.FoodOffer("50",""));
            Is("Regular",Words.FoodOffer("","Regular"));
            Is("Apple "+pair,Words.OfferLetter("marketOffer2x1","Apple !discount"));
            Is(pair,Words.OfferLetter("fastfoodOffer2x1","2für1"));
            Is(pair,Words.OfferLetter("marketOffer2x1","2x1"));
            Is("2x1",Words.OfferLetter("other","2x1"));
            var rich=new Words.StyledDocument();
            foreach(char c in "Start ")rich.Add(c,false,false);
            foreach(char c in "old\r\nnext")rich.Add(c,true,false);
            foreach(char c in "\n\ncheck")rich.Add(c,false,true);
            Is("Start\nCrossed out, old\nCrossed out, next\nIn red, check",rich.Finish(false));
            var correction=new Words.StyledDocument();
            foreach(char c in "One. Two!")correction.Add(c,true,false);
            Is("Crossed out, One.\nCrossed out, Two!",correction.Finish(false));
            Is("",Words.Document(null));
            string longBody=new string('x',94)+", "+new string('y',66)+".";
            string[] clauses=Words.Lines(Words.Document(longBody));
            Is(2,clauses.Length);Is(longBody,string.Join(" ",clauses));
            string wrapped=new string('x',94)+" "+new string('y',29)+" tail.";
            clauses=Words.Lines(Words.Document(wrapped));
            Is(2,clauses.Length);Is(35,clauses[1].Length);Is(wrapped,string.Join(" ",clauses));
            string token=new string('x',127)+"😃"+new string('z',40);
            Is(token,Words.Document(token).Replace("\n",""));
            Is(127,Words.Lines(Words.Document(token))[0].Length);
            PlayerPrefs.Lang="ch";Words.Sync();
            Is(2,Words.Lines(Words.Document(new string('点',60))).Length);
            PlayerPrefs.Lang="ko";Words.Sync();
            Is(2,Words.Lines(Words.Document(new string('글',81))).Length);
            PlayerPrefs.Lang="en";Words.Sync();
            PlayerPrefs.Lang="en";
            Is(false,Words.Sync());
            Is(3,Words.Lines("Now! How?\nNext.").Length);
            Is(3,Words.Lines("开门。进来！好吗？").Length);
            Is(1,Words.Lines("2.1").Length);
            Is("El Sr. Vega llamó.",Words.Lines("El Sr. Vega llamó. Siguiente.")[0]);
            Is(2,Words.Lines("Dr. Lee met Mrs. Clark. All done.").Length);
            Is(2,Words.Lines("La Sra.\nOtro párrafo").Length);
            Is(2,Words.Lines("LASR. Siguiente.").Length);
            Is(2,Words.Lines("Prof. Dr. Klein ist hier. Fertig.").Length);
            Is("ab😃def",string.Concat(new List<string>(Words.Phrases("ab😃def",3)).ToArray()));
            Is("😃a😃",string.Concat(new List<string>(Words.Phrases("😃a😃",1)).ToArray()));
            var testView=new View("sim","test");
            var covered=new View("sim","test");
            Is(true,testView.SameContent(covered));
            testView.Reading="Another page";
            Is(false,testView.SameContent(covered));
            covered.Reading=testView.Reading;
            covered.Choice=true;
            Is(false,testView.SameContent(covered));
            Is(false,testView.SameContent(null));
            var item=testView.Add("a","One",null).More("One","Two. Three.").Lock(true);
            var window=new View("mail","Example");
            var original=new object();
            var message=window.Read("one","Inbox entry").BoundTo(original);
            var later=window.Read("two","Another entry");
            window.AppRows=window.Rows.Count;
            var restore=window.Read("resume","Restore");
            Is(message,window.OnReturn("resume"));
            Is(later,window.OnReturn("two"));
            Is(restore,window.Find("resume"));
            Is(null,window.OnReturn("missing"));
            Is(false,message.SameControl(null));
            Is(false,message.SameControl(later));
            Is(true,message.SameControl(new Row("one","Read","",null).BoundTo(original)));
            Is(false,message.SameControl(new Row("one","Inbox entry","",null).BoundTo(new object())));
            var inbox=new View("inbox","Inbox"){InboxSize=2,InboxOffset=0};
            var oldMail=new Row("mail1","Same title","",null).BoundTo(original);
            var duplicate=inbox.Read("mail1","Same title").BoundTo(new object());
            var moved=inbox.Read("mail2","Same title").BoundTo(original);
            Is(false,oldMail.SameEntry(duplicate));
            Is(false,oldMail.SameEntry(null));
            Is(false,oldMail.SameControl(moved));
            Is(moved,inbox.FollowMail(oldMail,duplicate,0));
            Is(moved,inbox.FollowMail(moved,moved,1));
            Is(duplicate,inbox.FollowMail(null,duplicate,0));
            var gone=new View("inbox","Inbox"){InboxSize=1,InboxOffset=0};
            gone.Read("mail1","Same title").BoundTo(duplicate.Entry);
            gone.AppRows=gone.Rows.Count;
            var notice=gone.FollowMail(moved,null,1);
            Is("mailMissing",notice.Id);
            Is(2,gone.AppRows);
            Is(null,notice.Do);
            Is(notice,gone.Rows[1]);
            Is(moved,inbox.FollowMail(notice,null,1));
            Is(duplicate,window.FollowMail(oldMail,duplicate,0));
            Is(item,testView.Find("a"));
            Is(true,item.Disabled);
            Is(3,item.Details.Count);
            Is(item.Label,item.Details[0]);
            testView.Read("b","");Is(1,testView.Rows.Count);
            var mail=testView.Read("open.email1","Inbox");
            testView.Read("dismiss.chat0","Close");
            var chat=testView.Read("open.chat0","New chat");
            var phone=testView.Read("answer","Answer");
            var turn=testView.Read("turn","Turn");
            Is(phone,testView.NextNotice(item,true,true));
            Is(chat,testView.NextNotice(phone,true,true));
            Is(turn,testView.NextNotice(chat,true,true));
            Is(mail,testView.NextNotice(turn,true,true));
            Is(phone,testView.NextNotice(mail,true,true));
            chat.Lock(true);
            Is(mail,testView.NextNotice(null,false,false));
            mail.Lock(true);
            Is(null,testView.NextNotice(null,false,false));
            var door=testView.Read("door","Door");
            Is(door,testView.NextNotice(null,false,true));
            var popup=new View("bed","Bed");
            popup.Read("hours","Hours");
            Is(null,popup.NextNotice(null,true,true));
            var backToChat=popup.Read("open.chat3","Return to the desk");
            var backToPhone=popup.Read("answer","Return to the desk");
            var backToDoor=popup.Read("door","Front door");
            Is(backToPhone,popup.NextNotice(null,true,true));
            Is(backToChat,popup.NextNotice(backToPhone,true,true));
            Is(backToDoor,popup.NextNotice(backToChat,true,true));
            Is(backToPhone,popup.NextNotice(backToDoor,true,true));
            var group=testView.Read("circle.A","Group");
            var otherGroup=testView.Read("circle.B","Other group");
            Is(null,testView.NextNotice(null,false,false));
            testView.CanNameGroups=true;
            mail=testView.Read("open.email2","Other mail");
            Is(group,testView.NextNotice(door,false,true));
            Is(otherGroup,testView.NextNotice(group,false,true));
            Is(mail,testView.NextNotice(otherGroup,false,true));
            otherGroup.Lock(true);
            Is(mail,testView.NextNotice(group,false,true));
            testView.Choice=true;
            Is(mail,testView.NextNotice(null,false,false));
        }
        void CalendarAndWorkCases() {
            Is(2,Schedule.FirstDay(2,11,"3"));
            Is(2,Schedule.FirstDay(3,0,"3"));
            Is(9,Schedule.FirstDay(10,8,"10"));
            Is(10,Schedule.FirstDay(10,9,"11"));
            Is(10,Schedule.FirstDay(10,9,""));
            Is(9,Schedule.FirstDay(10,2,""));
            Is(1,Schedule.FirstDay(1,0,null));
            for(int from=0;from<24;from++)
                for(int to=0;to<24;to++)
                    for(int h=0;h<24;h++)
                        Is((h+24-from)%24 < (to==from ? 24 : (to+24-from)%24),Schedule.Open(from,to,h));
            Is("From 05:00 to 13:00",Schedule.Hours(5,13));
            Is("All day",Schedule.Hours(0,0));
            Is("Plus 3",Words.Effect(3));
            Is("Minus 2",Words.Effect(-2));
            Is("0",Words.Effect(0));
            Is("",Words.Effect(null));
            PlayerPrefs.Lang="es";Words.Sync();
            Is("Menos 3",Words.Effect("−3"));
            Is("Más 10",Words.Effect("+10"));
            Is("De 21:00 a 05:00",Schedule.Hours(21,5));
            Speech.spoken.Clear();
            Say("<b>90$</b>. (6$). -$5");
            Is("90 dólares. (6 dólares). Menos 5 dólares",Speech.spoken[0]);
            Say("1$");
            Is("1 dólar",Speech.spoken[1]);
            Speech.spoken.Clear();
            PlayerPrefs.Lang="en";Words.Sync();
        }
        void BufferCases() {
            var r=new Review("test");
            Is(L("empty"),r.Read(1));
            r.Add("old");
            r.Add("new");
            Is("new",r.Read(1));
            r.Add("newer");
            Is("old",r.Read(1));
            Is(L("bottom","old"),r.Read(1));
            Is("new",r.Read(-1));
            Is("newer",r.Read(-1));
            Is(L("top","newer"),r.Read(-1));
            for(int i=1;i<=220;i++)r.Add(i.ToString());
            Is(200,r.Lines.Count);
            Is("21",r.Lines[199]);
            r.Replace(new[]{"a","b"},false);
            Is("a",r.Read(1));
            r.Replace(new[]{"a","b"},true);
            Is("b",r.Read(1));
            r.Replace(new[]{"Motion","Press","Red"},true);
            Is("Press",r.Read(1));
            r.Replace(new[]{"Motion","Press","Green"},true,true);
            Is("Green",r.Read(1));
            r.Replace(new[]{"Motion","Press","Red"},true,true);
            Is("Red",r.Read(1));
            r.Replace(new[]{"Motion","Press","Red"},true,true);
            Is(L("bottom","Red"),r.Read(1));
            r.Replace(new[]{"Motion","Press","Red","Red"},true,true);
            Is("Red",r.Read(1));
            Is(3,r.Cursor);
            r.Replace(new[]{"Motion","Press"},true,true);
            Is(1,r.Cursor);
            r.Replace(new[]{"Motion","Turn"},true,true);
            Is("Turn",r.Read(1));
            r.Replace(new string[0],true,true);
            Is(-1,r.Cursor);
            r.Replace(new[]{"12","Hungry","50"},false,true);
            Is("12",r.Read(1));
            r.Replace(new[]{"13","Fed","50"},false,true);
            Is("Fed",r.Read(1));
            r.Replace(new[]{"14","Fed","45"},false,true);
            Is("45",r.Read(1));
            r.Replace(new[]{"New","Page"},false);
            Is("New",r.Read(1));
            RememberStory("First. Second! Third.");
            Is("First.",story.Read(1));
            Is("Second!",story.Read(1));
        }
        void Tick(float seconds){Time.realtimeSinceStartup=seconds;Drain();}
        void Voice(string expected) {
            Is(expected,string.Join(",",Speech.spoken.ToArray()));
            Speech.spoken.Clear();
        }
        void EchoCases() {
            Speech.spoken.Clear();
            view=new View("monitor","Monitor");
            row=view.Read("camera1","First");
            Tick(1);MoveEcho("",false);Voice("First");
            Tick(1.09f);row=view.Read("camera2","Second");MoveEcho("",false);
            Tick(1.27f);row=view.Read("camera3","Third");MoveEcho("",false);
            Tick(1.51f);Voice("");
            Tick(1.53f);Voice("Third");
            Tick(1.9f);MoveEcho("Group",false);Voice("Group,Third");
            Tick(2f);MoveEcho("",false);
            row=view.Read("camera4","Fourth");Tick(2.4f);Voice("");
            Tick(3);MoveEcho("",true);Tick(3.41f);Voice("");
            row=view.Read("camera14","Fourteen");MoveEcho("",true);
            Tick(3.83f);Voice("");
            Tick(3.91f);Voice("Fourteen");
            Tick(4);MoveEcho("",true);ClearEcho();Tick(4.5f);Voice("");
            Tick(5);MoveEcho("",true);Manual("Repeat");Tick(5.5f);Voice("Repeat");
            Tick(6);MoveEcho("",true);view=new View("help","Help");Tick(6.6f);Voice("");
            Tick(7);row=view.Read("key","Old").BoundTo(new object());MoveEcho("",true);
            row=new Row("key","Changed","",null).BoundTo(new object());
            Tick(7.5f);Voice("");
            Tick(8);MoveEcho("",true);row.Label="Refreshed";Tick(8.5f);Voice("Refreshed");
        }
        void ScheduleCases() {
            view=new View("camera","Test");
            QueueLine("caption","old",3,6,0,"camera");
            QueueLine("caption","actual",3,6,0,"camera");
            QueueLine("scene","art",1,9,0,"camera");
            Tick(0);Voice("actual");
            Tick(.1f);Voice("");
            Tick(.5f);Voice("art");
            QueueLine("notice","wrong view",3,9,0,"shop");
            QueueLine("scene","expired",1,.2f,0,"camera");
            Tick(1.0f);Voice("");Is(0,waiting.Count);
            var room=new View("room","Home");
            var door=room.Read("door","Door with a note");
            QueueLine("doorNote","Note",3,3,0,"");
            QueueLine("knock","Knock",3,3,0,"");
            QueueLine("ring","Telephone",3,3,0,"");
            Is(true,FocusUpdate(room,room.Read("bed","Bed"),false));
            Is(3,waiting.Count);
            Is(true,FocusUpdate(room,door,false));
            Is(1,waiting.Count);
            Is("ring",waiting[0].Key);
            waiting.Clear();
            var feed=new View("feed.test","Camera");
            var record=feed.Read("record","Record");
            feed.Read("notice","Recording");
            Is(true,FocusUpdate(feed,record,true));
            QueueLine("notice","Recording",3,3,0,feed.Id);
            Is(true,FocusUpdate(feed,record,false));
            Is(false,FocusUpdate(feed,record,true));
            Is(1,waiting.Count);
            waiting.Clear();
            QueueLine("scene","lower priority",1,9,0,"camera");
            QueueLine("hint","higher priority",2,9,0,"camera");
            Tick(1.1f);Voice("higher priority");
            QueueLine("dialog","alert",3,9,0,"camera");
            Tick(1.2f);Voice("alert");
            overlay="settings";Tick(2f);Voice("");
            overlay="";Tick(2.1f);Voice("lower priority");
            Picture("one","original","camera");
            Tick(3.2f);Voice("original");Is("original",lastPicture);
            Picture("open","visible briefly","camera");
            Picture("one","again","camera");
            Tick(4.5f);Voice("");
            Is("again",lastPicture);
            options.Pictures=1;
            Picture("one","once","camera");
            Tick(55);Voice("");
            options.Pictures=0;
            Picture("two","manual","camera");
            Tick(58);Voice("");Is("manual",lastPicture);
            QueueLine("action.test","skipped",2,3,0,"camera");
            Tick(59);Voice("");
            options.Pictures=2;
            QueueLine("action.test","spoken",2,3,0,"camera");
            Tick(60);Voice("spoken");Is(60f,spokenAt["action.test"]);
            Tick(61);
            current=focus;
            row=view.Read("motion","What is happening");
            string line="The press is moving in a circle over the belt.";
            focus.Replace(new[]{row.Label,line},true);
            QueueLine("action.test",line,2,9,0,"camera");
            QueueLine("scene","art",1,9,0,"camera");
            QueueLine("card","brief flash",2,9,0,"camera");
            ReviewKey("up");Voice(line);
            Is(1,waiting.Count);
            Is(61f,spokenAt["action.test"]);
            QueueLine("dialog","now",3,9,0,"camera");
            Tick(61.1f);Voice("now");
            Tick(62);Voice("");
            Tick(63.8f);Voice("brief flash");
            current=status;
            QueueLine("scene","other picture",1,9,0,"camera");
            ReviewLine("Balance");Voice("Balance");
            Tick(64);Voice("");
            Tick(64.8f);Voice("other picture");
        }
        void CircleCases() {
            var before=new View("diary.test.all","Notes"){CanNameGroups=true};
            view=new View(before.Id,before.Title){CanNameGroups=true};
            row=view.Read("clue.one","One clue");
            var circle=view.Read("circle.A","Group");
            Tick(100);
            NewCircles(before,view,row);
            NewCircles(view,view,row);
            Is(1,waiting.Count);
            Tick(100.3f);Voice(L("newCircle",circle.Label));
            Tick(104);
            NewCircles(before,view,circle);Is(0,waiting.Count);
            NewCircles(before,view,row);
            row=circle;
            Tick(104.3f);Voice("");Is(0,waiting.Count);
            row=view.Find("clue.one");
            NewCircles(before,view,row);
            view.Rows.Remove(circle);
            Tick(104.7f);Voice("");Is(0,waiting.Count);
            view.Rows.Add(circle);
            options.Alerts=false;
            NewCircles(before,view,row);Is(0,waiting.Count);
            options.Alerts=true;
            view.CanNameGroups=false;
            NewCircles(before,view,row);Is(0,waiting.Count);
        }
        void ReadingCases() {
            view=new View("one","test");
            Tick(65);
            DocumentChanged("","First. Second.",true);
            Is("First.",story.Lines[0]);
            Is("Second.",story.Lines[1]);
            Tick(66);Voice("First.");
            Tick(66.1f);Voice("");
            view=new View("two","test");
            Tick(67);Voice("");
            DocumentChanged("","Third. Fourth.",true);
            Tick(68);Voice("Third.");
            CancelReading();
            Tick(69);Voice("");
            ReadPage("Third. Fourth.",false);
            Tick(70);Voice("Third.");
            Tick(71);Voice("Fourth.");
            DocumentChanged("Third. Fourth.","Third. Fourth. Fifth.",false);
            Voice("Fifth.");
            DocumentChanged("Third. Fourth.","Third. Fourth.\n* Fifth.",false);
            Voice("Fifth.");
            DocumentChanged("Third. Fourth. Fifth.","Third. Fourth.",false);
            Tick(72);Voice("");
            DocumentChanged("","Old.",true);
            DocumentChanged("","Current.",true);
            Tick(73);Voice("Current.");
            // At the top pace a long page goes out without waiting for speech.
            string words="The quick reader never has to stop between one part of the page and another part";
            options.Rate=200;
            Tick(80);ReadPage(words+". "+words+".",false);
            int before=Speech.spoken.Count;
            for(int i=0;i<=20;i++)Tick(80+i*.1f);
            Is(true,Speech.spoken.Count-before>=3);Is(0,reading.Count);
            Speech.spoken.Clear();options.Rate=20;
            // Unsplit, the page is one line and long sentences stay whole in review.
            Words.Whole=true;
            Is(1,Words.Lines(Words.Document(words+", "+words+".")).Length);
            Tick(120);ReadPage("Dear member,\n"+words+".\n120 dollars\nThanks!",false);
            Tick(121);Voice("Dear member, "+words+". 120 dollars. Thanks!");Is(0,reading.Count);
            Tick(140);Voice("");
            Words.Whole=false;
            Is(true,Words.Lines(Words.Document(words+", "+words+".")).Length>1);
        }
        // A grid or enlarged view with a picture in the thumbnail panel.
        static View Beside(string id,string key,string title,string signs,string art,params string[] motion) {
            var v=new View(id,id);
            v.Pinned=new View("feed."+key,title){Message=signs,Description=art};
            for(int i=0;i<motion.Length;i++)v.Pinned.Motion.Add(new ActionCue{Key=motion[i],Rank=motion.Length-i});
            return v;
        }
        void Watch(View next){PinnedEvents(view,next);view=next;}
        void PinnedCases() {
            const string a="action.callCenter.A.blue",b="action.callCenter.A.beacon";
            string sayA="Cage 1. "+Words.Get(a),sayB="Cage 1. "+Words.Get(b);
            waiting.Clear();spokenAt.Clear();reading.Clear();quietUntil=0;overlay="";Speech.spoken.Clear();
            Tick(1000);Voice("");
            view=new View("monitor","Grid");
            // Pinning describes the picture, then its signs and movement.
            Watch(Beside("monitor","x.A","Cage 1","Exit","A hall",a));
            Tick(1000.35f);Voice("Cage 1. A hall");Tick(1002);Voice("Cage 1. Exit");Tick(1004);Voice(sayA);
            Watch(Beside("monitor","x.A","Cage 1","Exit","A hall",a));
            Tick(1010);Voice("");
            // It continues when another camera is enlarged, without a repeat.
            Watch(Beside("feed.y.A","x.A","Cage 1","Exit","A hall",a));
            Tick(1011);Voice("");
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A hall",a));
            Tick(1012);Voice("Cage 1. Closed");
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall",a));
            Tick(1020);Voice("Cage 1. A dark hall");
            // The enlarged camera goes first.
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall",b));
            QueueLine("dialog","Hello",3,4,.42f,"feed.y.A");
            QueueLine("action.main","Main",1,14,.42f,"feed.y.A");
            Tick(1021.5f);Voice("Hello");Tick(1023);Voice("Main");Tick(1025);Voice(sayB);
            // A movement that ended before a gap is dropped.
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall"));
            Tick(1100);
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall",a));
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall"));
            Tick(1101);Voice("");
            // Following a camera repeats a movement even with one description per scene.
            options.Pictures=1;
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall",a));
            Tick(1102);Voice(sayA);
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall"));
            Watch(Beside("feed.y.A","x.A","Cage 1","Closed","A dark hall",a));
            Tick(1110);Voice("");
            // Without descriptions, only signs. With the setting off, nothing.
            options.Pictures=0;
            Watch(Beside("feed.y.A","x.A","Cage 1","Sold","A hall",b));
            Tick(1111);Voice("Cage 1. Sold");Tick(1113);Voice("");
            options.Pictures=2;options.Pinned=false;
            Watch(Beside("feed.y.A","x.A","Cage 1","Bought","A hall",a));
            Tick(1115);Voice("");
            options.Pinned=true;
            // Another pinned cage, another screen and static all clear the queue.
            Watch(Beside("monitor","x.A","Cage 1","One","A hall"));
            Watch(Beside("monitor","x.A","Cage 1","Two","A hall"));
            Watch(Beside("monitor","z.A","Cage 10","Two","A hall"));
            Tick(1117);Voice("Cage 10. A hall");Tick(1119);Voice("Cage 10. Two");
            Watch(Beside("monitor","z.A","Cage 10","Three","A hall"));
            Watch(new View("inbox","Mail"));
            Tick(1121);Voice("");
            // Coming back to the same pinned cage does not describe it again.
            Watch(Beside("monitor","z.A","Cage 10","Three","A hall"));
            Tick(1180);Voice("");
            var tuning=Beside("monitor","x.A","Cage 1","","",a);tuning.Pinned.Tuning=true;
            Watch(tuning);Tick(1190);Voice("");
            // Once the static clears. An opened camera is not told twice.
            Watch(Beside("monitor","x.A","Cage 1","One","A hall",a));
            Tick(1190.5f);Voice("Cage 1. A hall");Tick(1192);Voice("Cage 1. One");Tick(1194);Voice(sayA);
            Watch(new View("monitor","Grid"));
            Watch(Beside("monitor","x.A","Cage 1","","A hall"));Tick(1200);Voice("");
            Is(sayA,events.Lines[0]);
            // Keys after the club's mouse instructions.
            Is("",Words.MailKeys(null));Is("",Words.MailKeys("mission"));
            foreach(string id in new[]{"rightMonitor","recAvailable","nightVisionAvailable","multicamAvailable"}) {
                string keys=Words.MailKeys(id);
                Is(true,keys.Contains(Words.Get("tools")));Is(false,keys.Contains("{"));
            }
            Is(true,Words.MailKeys("rightMonitor").Contains(Words.Get("swap")));
            view=null;waiting.Clear();
        }
        void AngleCases() {
            // Every lamp is named once, however many start together.
            var lamps=new Flashes();
            Is(true,lamps.Update("3",true,false,0));Is(false,lamps.Update("3",true,false,1));
            Is(true,lamps.Update("7",true,false,1));Is("3,7",string.Join(",",lamps.Unsaid.ToArray()));
            lamps.Unsaid.Clear();
            // Dropped for a moment it is the same flash, later a new one.
            Is(false,lamps.Update("3",false,false,2));Is(false,lamps.Update("3",true,false,2.5f));
            lamps.Update("3",false,false,3);lamps.Update("3",false,false,4.5f);
            Is(true,lamps.Update("3",true,false,5));
            lamps.Unsaid.Clear();
            lamps.Update("3",false,false,6);Is(true,lamps.Update("3",true,false,7.5f));
            // A short flash is still named. The cage being watched is not,
            // nor when the player leaves it with the lamp lit.
            Is(false,lamps.Update("3",false,false,7.6f));Is(1,lamps.Unsaid.Count);
            Is(false,lamps.Update("9",true,true,8));Is(false,lamps.Update("9",true,false,9));
            Is(1,lamps.Unsaid.Count);
            lamps.Clear();Is(true,lamps.Update("9",true,false,9));
            // L goes round the list from the current cage.
            var order=new[]{"1","2","9"};
            lamps.Update("2",false,false,9);
            Is("9",lamps.Next(order,"",true));Is(null,lamps.Next(order,"9",false));Is("9",lamps.Next(order,"9",true));
            lamps.Update("1",true,false,10);
            Is("1",lamps.Next(order,"",true));Is("9",lamps.Next(order,"1",false));Is("1",lamps.Next(order,"9",false));
            lamps.Update("1",false,false,11);Is("9",lamps.Next(order,"1",false));
            // The newest first, also when an older one is lit before it.
            lamps.Clear();lamps.Update("1",true,false,20);lamps.Update("9",true,false,21);lamps.Update("2",true,false,22);
            Is("2",lamps.Next(order,"",true));Is("9",lamps.Next(order,"2",false));Is("1",lamps.Next(order,"9",false));
            Is("2",lamps.Next(order,"1",false));Is("9",lamps.Next(order,"2",false));
            lamps.Clear();Is(null,lamps.Next(order,"",true));Is(null,lamps.Next(new string[0],"",true));
            // Stay through a conversation, then go where the next one starts.
            var turn=new Follow();
            Is(true,turn.Turn("","a",10));Is(false,turn.Turn("","",10));
            Is(false,turn.Turn("b","a",11));Is(false,turn.Turn("","c",12));
            Is(true,turn.Turn("","c",12.4f));
            turn.Reset();Is(true,turn.Turn("","c",12.4f));
            // An angle chosen by hand stays, until its own conversation ends.
            turn.Hold(20);Is(false,turn.Turn("","d",39));Is(true,turn.Turn("","d",42));
            turn.Hold(50);Is(false,turn.Turn("e","",51));Is(true,turn.Turn("","d",53));
            // The same song at both angles is heard once, a new line is not missed.
            Is(false,turn.Turn("song","song",60));Is(false,turn.Turn("","song",65));Is(false,turn.Turn("","song",110));
            Is(true,turn.Turn("","new",66));Is(true,turn.Turn("","song",125));
            // One view with two pictures.
            var a=new View("feed.x.both","Cage 3"){Description="Hall. Lit. Bedroom. Lit.",Scenes=new[]{"Hall. Lit.","Bedroom. Lit."}};
            var b=new View("feed.x.both","Cage 3"){Description="Hall. Lit. Bedroom. Dark.",Scenes=new[]{"Hall. Lit.","Bedroom. Dark."}};
            Is("Bedroom. Dark.",b.ArtSince(a));Is("",b.ArtSince(b));Is(b.Description,b.ArtSince(null));
            Is("Other",new View("z","z"){Description="Other"}.ArtSince(a));
            b.Places.Add(new[]{"action.x.A.","Hall"});b.Places.Add(new[]{"action.x.B.","Bedroom"});
            Is("Bedroom",b.PlaceOf("action.x.B.sit"));Is("",b.PlaceOf("action.y.A.sit"));
            // Alerts reach the reader behind a long description and in Help.
            waiting.Clear();spokenAt.Clear();Speech.spoken.Clear();overlay="help";view=b;lastKey=-10;
            lampNames["3"]="Cage 3";lampNames["7"]="Cage 7";
            Tick(2000);quietUntil=2010;
            flashes.Update("3",true,false,2000);SayFlashes();
            flashes.Update("7",true,false,2000);SayFlashes();
            Tick(2000.3f);Voice(L("flashingMany",L("choice","Cage 3","Cage 7")));Is(0,flashes.Unsaid.Count);
            overlay="";
            // After a key press it waits, so the reader is not silenced.
            Tick(2020);lastKey=2020;flashes.Clear();flashes.Update("3",true,false,2020);SayFlashes();
            Tick(2020.4f);Voice("");Tick(2020.7f);Voice(L("flashing","Cage 3"));
            Tick(2030);options.LedStyle=1;flashes.Clear();flashes.Update("3",true,false,2030);SayFlashes();
            Tick(2030.3f);Voice("Cage 3");options.LedStyle=2;
            // A subtitle takes its clues along. An object is said alone.
            quietUntil=0;Tick(2040);
            QueueLine("dialog","Good night.",3,4,.1f,b.Id,"Bedroom");
            SayClues(new List<string>{"night"},b.Id);
            Tick(2040.2f);Voice("Bedroom. Good night. "+L("word","night"));
            QueueLine("dialog","Sleep well.",3,4,.1f,b.Id,"Bedroom");
            Tick(2045);QueueLine("dialog","Hello.",3,4,.1f,b.Id,"Hall");
            Tick(2045.2f);Voice("Hall. Hello.");
            SayClues(new List<string>{"hat","umbrella"},b.Id);
            Tick(2045.5f);Voice(L("newClues",L("choice","hat","umbrella")));
            options.Alerts=false;SayClues(new List<string>{"hat"},b.Id);Tick(2046);Voice("");options.Alerts=true;
            // The place is said after a change, unless a line said it first.
            Tick(2060);QueueLine("place","Bedroom",3,6,.35f,b.Id,"Bedroom");
            QueueLine("dialog","Yes.",3,4,.1f,b.Id,"Bedroom");
            Tick(2060.2f);Voice("Bedroom. Yes.");Tick(2060.5f);Voice("");
            QueueLine("place","Hall",3,6,.35f,b.Id,"Hall");Tick(2061);Voice("Hall");
            view=null;waiting.Clear();heardPlace="";
        }
        void SignalCases() {
            // Contacts loaded with a save are old news. New ones are told once,
            // and again if the word was erased and noted anew.
            var held=new Held();
            Is(0,held.Update(new[]{"a.phone"}).Count);
            Is(0,held.Update(new[]{"a.phone"}).Count);
            Is("b.chat",string.Join(",",held.Update(new[]{"a.phone","b.chat"}).ToArray()));
            Is(0,held.Update(new[]{"a.phone","b.chat"}).Count);
            Is(0,held.Update(new[]{"a.phone"}).Count);
            Is("b.chat",string.Join(",",held.Update(new[]{"b.chat"}).ToArray()));
            held.Clear();
            Is(0,held.Update(new[]{"c.phone"}).Count);
            var bank=new Activity();
            Is(false,bank.Observe("1",true,true,0)); // Already lit on entry.
            Is(false,bank.Observe("2",false,true,0));
            Is(false,bank.Observe("1",false,true,1));
            Is(true,bank.Observe("1",true,true,2));
            Is(true,bank.Observe("2",true,true,2));
            Is("1",bank.Take());
            Is("2",bank.Take());
            Is(null,bank.Take());
            Is(false,bank.Observe("1",true,true,2.1f));
            bank.Observe("1",false,true,2.2f);
            Is(false,bank.Observe("1",true,true,2.5f));
            bank.Observe("1",false,true,3);
            Is(false,bank.Observe("1",true,false,4)); // Selected.
            Is(false,bank.Observe("1",true,true,4.1f));
            bank.Observe("1",false,true,5);
            Is(true,bank.Observe("1",true,true,6));
            bank.Observe("1",false,true,6.1f);
            Is(null,bank.Take()); // No longer active.
            Is(true,bank.Observe("1",true,true,7));
            bank.StopSounds();
            Is(null,bank.Take());
            bank.Clear();
            Is(false,bank.Observe("1",true,true,9));
        }
        void ClueCases() {
            var article=new View("web.News","Article");
            object story=new object();
            article.Add("link1","Title",delegate{}).Clue("word",false).BoundTo(story);
            Is(true,article.OffersClue(story,"word"));
            Is(false,article.OffersClue(new object(),"word"));
            Is(false,article.OffersClue(story,"other"));
            Is(false,article.OffersClue(story,""));
            var live=new View("feed.example","Feed"){ClueKeys=true};
            Is(true,live.ClueKeys);
            Is(true,live.CameraCaptions);
            var read=live.Read("scene","Scene");
            live.Read("caption","Caption");
            live.Read("detail","Not a real clue").Clue("text",true);
            live.Add("link0","Unavailable",delegate{}).Clue("zero",true).Lock(true);
            Is(null,live.NextClue(read,false));
            Is(null,live.NextClue(read,true));
            var caption=live.Add("link1","One",delegate{}).Clue("first",true);
            var second=live.Add("link2","Two",delegate{}).Clue("second",true);
            var sign=live.Add("link3","Sign",delegate{}).Clue("wall",false);
            var clock=live.Add("item.time","10:05",delegate{}).Clue("time",false);
            Is(caption,live.NextClue(null,false));
            Is(caption,live.NextClue(clock,false));
            Is(second,live.NextClue(caption,false));
            Is(sign,live.NextClue(second,false));
            Is(clock,live.NextClue(sign,false));
            Is(caption,live.NextClue(second,true));
            var after=new View(live.Id,live.Title);
            after.Read("scene","Scene");
            var different=after.Add("link1","Unrelated",delegate{}).Clue("new",false);
            var later=after.Add("item.time","10:10",delegate{}).Clue("time",false);
            after.AppRows=after.Rows.Count;
            after.Read("exit","Back");
            Is(null,after.NextClue(later,true));
            Is(false,caption.SameClue(different));
            Is(false,caption.SameClue(null));
            Is(false,caption.SameClue(new Row("link1","One","",null).Clue("changed",true)));
            Is(false,caption.SameClue(new Row("link1","One","",null).Clue("first",true).At(new Behaviour())));
            Is(true,caption.SameClue(new Row("link1","One","",null).Clue("first",true)));
            Is(later,after.PreserveClue(clock,2,later));
            Is(3,after.AppRows);
            var missing=after.PreserveClue(caption,1,different);
            Is("missingClue",missing.Id);
            Is(4,after.AppRows);
            Is(null,missing.Do);
            Is(null,missing.Target);
            Is(true,missing.Label.Contains("One"));
            Is(missing,after.PreserveClue(missing,1,null));
            Is(Words.Get("clueAvailable"),missing.Label);
            Is(null,missing.Do);
            var clear=new View(live.Id,live.Title);
            var quiet=clear.PreserveClue(missing,1,null);
            Is(Words.Get("noClueHere"),quiet.Label);
            Is(null,quiet.Do);
            Is(quiet.Label,quiet.Details[0]);
            var snow=new View(live.Id,live.Title);
            snow.Tuning=true;
            var tuning=snow.PreserveClue(quiet,1,null);
            Is(Words.Get("ad.tuning"),tuning.Label);
            Is(null,tuning.Do);
            Is(Words.Get("noClueHere"),clear.PreserveClue(tuning,1,null).Label);
            Is(Words.Get("clueAvailable"),after.PreserveClue(tuning,1,null).Label);
            Is(missing,after.MissingClue(2,"No visible clues"));
            Is("No visible clues",missing.Label);
            Is(missing.Label,missing.Details[0]);
            Is(4,after.AppRows);
            Is(5,after.Rows.Count);
            Is(different,after.NextClue(missing,false));
            caption.Collected=true;
            Is(different,after.PreserveClue(caption,1,null));
            var prompt=new View("diary.test","Notes"){Choice=true,Urgent="reply"};
            var reply=prompt.Add("reply","Hang up",delegate{});
            var first=prompt.Add("link5","Next",delegate{}).Clue("next",false);
            Is(first,prompt.PreserveClue(caption,1,null));
            prompt.Rows.Remove(first);
            var done=prompt.PreserveClue(caption,1,null);
            Is(Words.Get("cluesDone"),done.Label);
            Is(null,done.Do);
            Is(null,done.Target);
            Is(reply,prompt.Find(prompt.Urgent));
            Is(done,prompt.PreserveClue(done,1,done));
            Is(null,prompt.NextClue(done,false));
            var untimed=new View("chat.live.test","Talk");
            untimed.Add("endChat","End",delegate{});
            Is("missingClue",untimed.PreserveClue(caption,1,null).Id);
            Is(null,new View("web.Wiki","Wiki").PreserveClue(caption,1,null));
            Is(true,new View("clip.still","Player").CameraCaptions);
            var play=new View("clip.demo","Player");
            play.ClipStatus(null,"Playing","A");
            Is(null,play.ChangeText);
            var pause=new View(play.Id,play.Title);
            pause.ClipStatus(play,"Paused","A");
            Is("Paused",pause.ChangeText);
            var resume=new View(play.Id,play.Title);
            resume.ClipStatus(pause,"Playing","A");
            Is("Playing",resume.ChangeText);
            var next=new View(play.Id,play.Title);
            next.ClipStatus(resume,"Playing","B");
            Is("B",next.ChangeText);
            var silent=new View(play.Id,play.Title);
            silent.ClipStatus(next,"Playing","");
            Is("",silent.ChangeText);
            var stop=new View(play.Id,play.Title);
            stop.ClipStatus(next,"Stopped","");
            Is("Stopped",stop.ChangeText);
            var fresh=new View("clip.other",play.Title);
            fresh.ClipStatus(next,"Playing","C");
            Is(null,fresh.ChangeText);
            var sending=new View("sendingClip",play.Title);
            var result=new View(play.Id,play.Title);
            result.ClipStatus(sending,"Paused","",true);
            Is("reply",result.Preferred);
            var again=new View(play.Id,play.Title);
            again.ClipStatus(result,"Paused","",true);
            Is("",again.Preferred);
            var noResult=new View(play.Id,play.Title);
            noResult.ClipStatus(sending,"Stopped","");
            Is("",noResult.Preferred);
            var notebook=new View("diary.demo.all","Notebook");
            var reopened=new View(play.Id,play.Title);
            reopened.ClipStatus(notebook,"Stopped","");
            Is("play",reopened.Preferred);
            var asking=new View("sendClip","Confirm");
            asking.ClipPrompt(next);
            var waiting=new View("sendClip","Confirm");
            waiting.ClipPrompt(asking);
            var busy=new View("sendingClip",play.Title){Message="Sending. B"};
            busy.ClipStatus(waiting,"Sending","B");
            Is("Sending",busy.EntryText);
            Is("Sending. B",busy.Message);
            var accepted=new View(play.Id,play.Title);
            accepted.ClipStatus(busy,"Paused","B",true);
            Is("Paused",accepted.EntryText);
            Is("reply",accepted.Preferred);
            var changed=new View("sendingClip",play.Title);
            changed.ClipStatus(waiting,"Sending","C");
            Is(null,changed.EntryText);
            var cancelled=new View(play.Id,play.Title);
            cancelled.ClipStatus(waiting,"Playing","B");
            Is("Playing",cancelled.EntryText);
            Is(false,new View("web.News","Article").CameraCaptions);
            var empty=new View("feed.blank","Feed");
            var blank=empty.MissingClue(-1,"No visible clues");
            Is(0,empty.Rows.IndexOf(blank));
            Is(null,empty.NextClue(blank,false));
            var job=new View("job","Job"){ChangeText="Hours changed"};
            Is("Hours changed",job.ChangeText);
        }
        void PromptCases() {
            var before=new View("talk.door","Door"){Choice=true,Message="Question",Seconds=65,Back=delegate{}};
            before.Add("reply1","Yes",null);
            before.Add("reply2","No",null);
            var now=new View("talk.door","Door"){Choice=true,Message="Question",Seconds=10};
            now.Add("reply1","Yes",null);
            now.Add("reply2","No",null);
            Is(false,now.PromptChanged(before));
            now.Find("reply2").Label="Later";
            Is(true,now.PromptChanged(before));
            now.Find("reply2").Label="No";
            now.Message="Outcome";
            Is(true,now.PromptChanged(before));
            now.Choice=false;
            Is(true,now.PromptChanged(before));
            var clock=new ReplyClock();
            Is(false,clock.Warning(before,false));
            now.Choice=true;
            Is(false,clock.Warning(now,true));
            Is(true,clock.Warning(now,false));
            now.Seconds=9;
            Is(false,clock.Warning(now,false));
            Is(false,clock.Warning(now,true));
            Is(false,clock.Warning(now,false));
            Is(false,clock.Warning(before,false));
            Is(true,clock.Warning(now,false));
            Is(false,clock.Warning(null,false));
            now.Seconds=0;
            Is(false,clock.Warning(now,false));
            var typing=new View("chat.live.1","Conversation");
            typing.Add("skip","Skip",delegate{});
            var asking=new View(typing.Id,"Conversation"){Choice=true,Seconds=20};
            var answer=asking.Add("reply1","Reply",delegate{});
            clock.Observe(typing,asking,answer,10);
            Is(true,clock.Protect(asking,false,10.2f));
            clock.Observe(asking,asking,answer,10.4f);
            Is(true,clock.Protect(asking,true,10.55f));
            Is(false,clock.Protect(asking,true,10.7f));
            clock.Observe(typing,asking,answer,11);
            clock.AllowSelection();
            clock.Observe(asking,asking,answer,11.1f);
            Is(false,clock.Protect(asking,true,11.1f));
            asking.Seconds=1;
            clock.Observe(typing,asking,answer,12);
            Is(false,clock.Protect(asking,false,12.2f));
            Is(true,clock.Protect(asking,true,12.2f));
            clock.Observe(asking,typing,typing.Find("skip"),12.3f);
            Is(false,clock.Protect(typing,true,12.35f));
            var mail=new View("letter","Letter");
            clock.Observe(null,mail,mail.Add("reply","Reply",delegate{}),13);
            Is(false,clock.Protect(mail,false,13.1f));
        }
        void LocaleCases() {
            string[] languages={"en","es","ru","ch","ge","ko"};
            object[] values={2,3,7};
            int complete=0;
            foreach(string path in Directory.GetFiles(Path.Combine(Log.Dir,"Locale"),"*.txt")) {
                foreach(string line in File.ReadAllLines(path,System.Text.Encoding.UTF8)) {
                    if(line.Trim().Length==0 || line.StartsWith("#"))continue;
                    string[] row=line.Split('|');
                    Is(true,Words.Has(row[0]));
                    Is(languages.Length+1,row.Length);
                    complete++;
                    for(int i=0;i<languages.Length;i++) {
                        PlayerPrefs.Lang=languages[i];
                        Words.Sync();
                        string expected=string.Format(row[i+1],values);
                        string actual=L(row[0],values);
                        Is(expected,actual);
                        Is(false,string.IsNullOrEmpty(Clean(actual)));
                        Is(false,actual.Contains("{") || actual.Contains("}"));
                    }
                }
            }
            PlayerPrefs.Lang="en";Words.Sync();
            Console.WriteLine(complete+" rows with all six translations");
        }
        static int Main(string[] args) {
            try {Run(args);return 0;} catch(Exception ex){Console.Error.WriteLine(ex.ToString());return 1;}
        }
        static void Run(string[] args) {
            Log.Dir=Path.GetFullPath(args[0]);
            Words.Load();
            var access=new Access();
            access.PreferenceCases();access.TextCases();access.CalendarAndWorkCases();access.BufferCases();access.ScheduleCases();
            access.ReadingCases();access.SignalCases();access.ClueCases();access.PromptCases();
            var navigation=new Access();
            navigation.EchoCases();
            navigation.CircleCases();
            navigation.PinnedCases();
            navigation.AngleCases();
            access.n+=navigation.n;
            access.LocaleCases();
            Console.WriteLine(access.n+" logic assertions passed");
        }
    }
}
