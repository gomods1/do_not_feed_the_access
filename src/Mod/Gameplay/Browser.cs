using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        void Passage(View v,string id,string line,string art="") {
            if(line=="")line=art;
            if(line=="")return;
            string[] parts=Words.Lines(line);
            string label=parts.Length>1?parts[0]:line;
            if(line==art)art="";
            v.Add(id,label,delegate{ReadPage(line+"\n"+art,false);}).More(line,art);
            v.Note(line);
            if(art!="")v.Note(art);
        }
        View Browser(BrowserController b) {
            var root=b.gameObject;
            if(On(Child(root,"Shop")))return Store(b);
            string uri=Label(root,"BrowserBar/dirBar");
            string type="SearchScreen";
            foreach(string k in new[]{"Metayou","Wiki","Web","PhoneGuide","News","Maps","SearchResults"})
                if(On(Child(root,k))){type=k;break;}
            var page=Child(root,type);
            var v=new View("web."+type+"."+uri.GetHashCode(),L("site."+type));
            v.Group=L("webPage");
            v.Help="helpSite";
            var art=new List<string>();
            if(type=="SearchScreen") {
                v.Help="helpQuery";
                v.Description=L("ad.search");
                SearchTerms(v,b);
                Button(v,Part<diaryCollider>("diary"),"choose",L("openNotes"));
                if(v.Message=="")v.Message=L("queryHint");
                Passage(v,"footer",Label("searchButtonFooter"));
            } else if(type=="Metayou") {
                v.Title=Join(v.Title,Label("metayouName"));
                art.Add(Illustration("image",Get("metayouImage")));
                foreach(string s in new[]{"Status","Job","Email","Phone","Angle"})Passage(v,s,Label("metayou"+s));
                v.Group=L("posts");
                for(int i=1;i<=3;i++) {
                    var g=Child(page,"metayouPublishings/tplmetayouPublish"+i);
                    Passage(v,"post"+i,Label(g,"metayouPublishText"),Illustration("image",Child(g,"metayouPublishImage")));
                }
            } else if(type=="Wiki") {
                v.Title=Join(v.Title,Label("wikiName"));
                foreach(string s in new[]{"Category","Text","DataName","DataField1","DataField2","DataField3","DataField4"})
                    Passage(v,s,DisplayPage(Get("wiki"+s)));
                foreach(string s in new[]{"Header","Bottom"})art.Add(Illustration("image",Get("wikiImage"+s)));
            } else if(type=="News") {
                // The source comes first on the page. Start on the headline.
                v.Preferred="article";
                var source=Get("newSource");
                var controller=Part<TextController>(source);
                Passage(v,"source",Words.Byline(TextOf(source),controller?controller.originalText:null));
                Passage(v,"article",DisplayPage(Get("newAllText")));
                Passage(v,"angle",Label("newsAngle"));
                art.Add(Illustration("image",Get("newImage")));
            } else if(type=="PhoneGuide") {
                foreach(string s in new[]{"Name","Address","Phone","Tagline"})Passage(v,s,Label("phoneGuide"+s));
            } else if(type=="Maps") {
                Passage(v,"pin",Label("mapsText"));
                var map=Part<SpriteRenderer>("mapsImage");
                var pin=Part<SpriteRenderer>("mapsChincheta");
                if(map && map.enabled && On(map.gameObject) && map.sprite && map.sprite.texture) {
                    string marker="pin."+map.sprite.texture.name;
                    if(pin && pin.enabled && On(pin.gameObject) && pin.sprite && Words.Has(marker))
                        art.Add(L(marker));
                    art.Add(Illustration("image",map.gameObject));
                }
            } else if(type=="SearchResults") {
                Passage(v,"query",Label("searchSubject"));
                Passage(v,"empty",Label("searchNone"));
                foreach(var e in page.GetComponentsInChildren<searchEntryClick>()) {
                    if(e.data==null)continue;
                    var title=new List<string>();
                    foreach(var t in e.GetComponentsInChildren<TMP_Text>())title.Add(TextOf(t.gameObject));
                    Button(v,e,"result"+e.GetInstanceID(),Join(title.ToArray()));
                }
            } else if(type=="Web") {
                // The game builds these pages from ordered elements. Only read their active text and images.
                var blocks=new HashSet<string>();
                foreach(var t in page.GetComponentsInChildren<TMP_Text>()) {
                    if(!TextVisible(t,null))continue;
                    string text=DisplayPage(t.gameObject);
                    if(blocks.Add(text))Passage(v,"block"+t.GetInstanceID(),text);
                }
                foreach(var s in page.GetComponentsInChildren<SpriteRenderer>()) {
                    string caption=Illustration("image",s.gameObject);
                    if(caption!="" && !art.Contains(caption))art.Add(caption);
                }
            }
            if(art.Count>0)v.Description=Join(art.ToArray());
            if(v.Description!="")Passage(v,"picture",v.Description);
            v.Group=L("clues"); Links(v,page);
            v.Group=L("webActions");
            if(type!="SearchScreen")v.Add("restart",L("newQuery"),delegate{NewSearch(b);});
            Passage(v,"url",uri);
            return v;
        }
    }
}
