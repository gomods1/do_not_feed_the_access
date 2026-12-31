using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static bool TextVisible(TMP_Text t,Camera cam) {
            if(!t || !t.enabled || !t.gameObject.activeInHierarchy || t.color.a<.1f)return false;
            var r=t.GetComponent<Renderer>();
            return r && r.enabled && (!cam || ((cam.cullingMask & (1<<t.gameObject.layer))!=0 && Intersects(cam,r.bounds)));
        }
        static string PageCharacters(TMP_Text t,int first,int last) {
            if(!t || t.textInfo==null || first<0 || first>last || last>=t.textInfo.characterCount)return "";
            var buf=new StringBuilder();
            for(int i=first;i<=last;i++)buf.Append(t.textInfo.characterInfo[i].character);
            return buf.ToString();
        }
        static string Phrase(TMP_Text t,int first,int last){return Clean(PageCharacters(t,first,last));}
        // Expose an authored hyperlink as one phrase even if the game built a collider per syllable.
        void Links(View v,GameObject root,Camera cam=null,Feed feed=null,bool caption=false) {
            v.ClueKeys=true;
            if(!On(root))return;
            foreach(var text in root.GetComponentsInChildren<TextController>()) {
                if(feed!=null && !feed.HasText(text.name))continue;
                var t=text.GetComponent<TMP_Text>();
                if(!t || !t.enabled || t.color.a<.1f || !text.enabled || t.textInfo==null || !TextVisible(t,cam))continue;
                var links=t.textInfo.linkInfo;
                if(links==null || links.Length==0)continue;
                var targets=text.GetComponentsInChildren<TextControllerWordInterface>();
                var story=Controls.Field<storyController>(text,"sc");
                for(int i=0;i<Math.Min(links.Length,t.textInfo.linkCount);i++) {
                    var link=links[i];
                    int first=link.linkTextfirstCharacterIndex;
                    int last=first+link.linkTextLength-1;
                    if(t.textInfo.pageCount>1 && t.pageToDisplay>0 && t.pageToDisplay<=t.textInfo.pageCount) {
                        var page=t.textInfo.pageInfo[t.pageToDisplay-1];
                        if(last<page.firstCharacterIndex || first>page.lastCharacterIndex)continue;
                    }
                    string word=Phrase(t,first,last);
                    if(word=="")continue;
                    foreach(var target in targets) {
                        if(!target.enabled || target.first<first || target.last>last)continue;
                        bool moving=cam && TickerText(v,t);
                        if(moving && !OnTicker(cam,target.transform.position))continue;
                        var c=target.GetComponent<Collider>();
                        var c2=target.GetComponent<Collider2D>();
                        if(!((c && c.enabled)||(c2 && c2.enabled)))continue;
                        if(!text.checkInterval(target.first,target.last,false))continue;
                        string id="link"+text.GetInstanceID()+"."+first;
                        int index=i;
                        string keyword=link.GetLinkID();
                        if(v.OffersClue(story,keyword))break;
                        if(v.Find(id)==null) v.Add(id,L("word",word),delegate{
                            if(!target || !target.enabled || !target.gameObject.activeInHierarchy || !TextVisible(t,cam) ||
                                !text || !text.enabled || Controls.Field<storyController>(text,"sc")!=story ||
                                t.textInfo==null || index>=t.textInfo.linkCount || t.textInfo.linkInfo==null ||
                                index>=t.textInfo.linkInfo.Length || t.textInfo.linkInfo[index].GetLinkID()!=keyword ||
                                t.textInfo.linkInfo[index].linkTextfirstCharacterIndex!=first ||
                                t.textInfo.linkInfo[index].linkTextLength!=last-first+1 || target.first<first || target.last>last ||
                                !((c && c.enabled)||(c2 && c2.enabled)) || Phrase(t,first,last)!=word ||
                                (moving && (!cam || !OnTicker(cam,target.transform.position))) ||
                                !text.checkInterval(target.first,target.last,false)){Say(L("gone"));return;}
                            target.addKeyword();
                            if(!text || !target || !text.checkInterval(target.first,target.last,false))Collected(story,keyword,word);
                        }).At(target).BoundTo(story).Clue(keyword,caption,word);
                        break;
                    }
                }
            }
        }
        static string Labels(string prefix,params string[] suffixes) {
            var values=new List<string>();
            foreach(string part in suffixes) {
                var g=Get(prefix+part);
                var t=Part<TMP_Text>(g);
                if(t && t.color.a<.1f)continue;
                string text=TextOf(g);
                if(part=="Price")text=Words.Price(text);
                if(text!="" && !values.Contains(text))values.Add(text);
            }
            return Join(values.ToArray());
        }
    }
}
