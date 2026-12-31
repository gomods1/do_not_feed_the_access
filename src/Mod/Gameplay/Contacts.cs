using System.Collections;
using System.Collections.Generic;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        // The notebook draws a phone or chat icon beside a word that has
        // clickEvents. The rule for the icon is in keywordInterface.Update.
        // In this build the player takes every contact as a clue. Comparing
        // what the notebook holds would also catch one added any other way.
        readonly Held contacts=new Held();
        readonly Dictionary<string,Dictionary<string,bool>> contactWords=new Dictionary<string,Dictionary<string,bool>>();
        string justNoted="";
        static Dictionary<string,bool> ContactWords(storyController sc) {
            var found=new Dictionary<string,bool>();
            var data=sc.getStoryData();
            var words=data==null?null:data["keywords"] as Hashtable;
            if(words!=null)foreach(DictionaryEntry word in words) {
                var info=word.Value as Hashtable;
                var actions=info==null?null:info["clickEvents"] as UnityScript.Lang.Array;
                if(actions==null || actions.length==0 || !(word.Key is string))continue;
                bool chat=false;
                for(int i=0;i<actions.length;i++) {
                    var action=actions[i] as Hashtable;
                    if(action!=null && (action["type"] as string)=="setChat")chat=true;
                }
                found[(string)word.Key]=chat;
            }
            return found;
        }
        void WatchContacts() {
            var stories=main.@object.getStories();
            if(stories==null)return;
            var held=new Dictionary<string,string>();
            foreach(DictionaryEntry entry in stories) {
                var sc=entry.Value as storyController;
                if(!sc)continue;
                string id=sc.getStoryId();
                Dictionary<string,bool> words;
                if(string.IsNullOrEmpty(id))continue;
                if(!contactWords.TryGetValue(id,out words))contactWords[id]=words=ContactWords(sc);
                foreach(var word in words) {
                    if(!sc.checkKeyword(word.Key))continue;
                    string key=id+"."+word.Key;
                    // A stamped page disables its icons.
                    if(!string.IsNullOrEmpty(sc.diaryState)){held[key]="";continue;}
                    string text=L(word.Value?"nowChat":"nowCall");
                    if(key!=justNoted) {
                        var info=((Hashtable)sc.getStoryData()["keywords"])[word.Key] as Hashtable;
                        text=Join(L("cage",sc.getStoryNumber()),GameWord(info["text"]),text);
                    }
                    held[key]=text;
                }
            }
            foreach(string key in contacts.Update(held.Keys)) {
                string text=held[key];
                if(text=="")continue;
                Record(text);
                if(options.Alerts)QueueLine("contact."+key,text,2,12,.1f,"");
            }
        }
    }
}
