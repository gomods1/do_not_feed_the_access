using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        // Only a narrow strip of the long text mesh is visible. Announce a
        // sentence as the letters pass through the display, never all headlines.
        static bool OnTicker(Camera cam,Vector3 position) {
            float x=cam.WorldToViewportPoint(position).x;
            return x>.722f && x<.947f;
        }
        static bool TickerText(View v,TMP_Text t) {
            return (v.Id=="feed.youBetYourLife.A" || v.Id=="clip.youBetYourLife.A") && t.name.StartsWith("text",StringComparison.Ordinal);
        }
        static string ReadTicker(TMP_Text t,Camera cam) {
            if(t.textInfo==null || t.textInfo.characterCount==0)return "";
            var info=t.textInfo.characterInfo;
            int n=Math.Min(info.Length,t.textInfo.characterCount);
            int start=0,end=n-1,chosen=-1;
            float best=1;
            for(int i=0;i<n;i++) {
                if(!info[i].isVisible)continue;
                Vector3 p=t.transform.TransformPoint((info[i].bottomLeft+info[i].topRight)*.5f);
                if(!OnTicker(cam,p))continue;
                float dist=Mathf.Abs(cam.WorldToViewportPoint(p).x-.835f);
                if(dist<best){best=dist;chosen=i;}
            }
            if(chosen<0)return "";
            for(int i=0;i<n;i++) {
                if(".!?。！？".IndexOf(info[i].character)<0)continue;
                if(i+1<n && char.IsDigit(info[i+1].character))continue;
                if(i<chosen)start=i+1;
                else {end=i;break;}
            }
            return Phrase(t,start,end);
        }
        // The small green display uses classic TextMesh while the station name
        // and number plate use TextMesh Pro. Its value changes every few frames.
        static string FuelMeter(Feed f,Camera cam) {
            foreach(var text in f.Scene.GetComponentsInChildren<TextMesh>()) {
                if(!text.name.StartsWith("gas",StringComparison.Ordinal) || text.color.a<.1f)continue;
                var r=text.GetComponent<Renderer>();
                if(r && r.enabled && (cam.cullingMask & (1<<text.gameObject.layer))!=0 && Intersects(cam,r.bounds)) {
                    string value=Clean(text.text);
                    if(value!="")return L("fuelReadout",value);
                }
            }
            return "";
        }
        string meter="";
        void UpdateMeter(View v,string value) {
            if(value!="")v.Read("fuel",value);
            if(value==meter)return;
            waiting.RemoveAll(delegate(Pending p){return p.Key=="meter";});
            if(value!="") {
                if(options.SpeechBubbles)QueueLine("meter",value,2,5,.65f,v.Id);
            } else if(meter!="") {
                Record(meter);RememberStory(meter);
            }
            meter=value;
        }
        static string PlateText(string text) {
            var characters=new List<string>();
            foreach(char c in text)if(char.IsLetterOrDigit(c))characters.Add(c.ToString());
            return L("licensePlate",string.Join(" ",characters.ToArray()));
        }
    }
}
