using System;
using System.IO;
using System.Globalization;
using System.Text;

namespace DoNotFeedTheAccess {
    internal sealed class Preferences {
        public int Pictures=2, Rate=19, Volume=6, LedStyle=2;
        public readonly int[] Mix={8,9,10};
        public bool Braille=true, Hold=false, Hints=true, Show=true, Alerts=true, SpeechBubbles=true, ActionSpeech=true, Whole=true, Pinned=true, Angles=true;

        // At this pace a full phrase waits no longer than the shortest one,
        // so the next is always queued before any reader has finished.
        const int FastestRate=200;
        public void StepRate(int n) {
            int step=Rate>50 || (Rate==50 && n>0)?10:1;
            Rate=Clamp(Rate+n*step,8,FastestRate);
        }
        static int Clamp(int value,int lo,int hi){return Math.Max(lo,Math.Min(hi,value));}
        public void Read(string path) {
            if(!File.Exists(path))return;
            foreach(string line in File.ReadAllLines(path)) {
                int pos=line.IndexOf('='), n;
                if(pos<=0 || !int.TryParse(line.Substring(pos+1),NumberStyles.Integer,CultureInfo.InvariantCulture,out n))continue;
                string key=line.Substring(0,pos).Trim();
                switch(key) {
                    case "volume":Volume=Clamp(n,0,10);break;
                    case "ledStyle":LedStyle=Clamp(n,0,2);break;
                    case "relay":Mix[0]=Clamp(n,0,10);break;
                    case "paper":Mix[1]=Clamp(n,0,10);break;
                    case "pulse":Mix[2]=Clamp(n,0,10);break;
                    case "pictures":Pictures=Clamp(n,0,2);break;
                    case "rate":Rate=Clamp(n,8,FastestRate);break;
                    default:
                        if(n!=0 && n!=1)continue;
                        switch(key) {
                            case "braille":Braille=n==1;break;
                            case "whole":Whole=n==1;break;
                            case "pinned":Pinned=n==1;break;
                            case "angles":Angles=n==1;break;
                            case "hints":Hints=n==1;break;
                            case "hold":Hold=n==1;break;
                            case "status":Alerts=n==1;break;
                            case "focus":Show=n==1;break;
                            case "actions":ActionSpeech=n==1;break;
                            case "conversation":SpeechBubbles=n==1;break;
                        }
                        break;
                }
            }
        }

        static int B(bool value){return value?1:0;}
        public void Save(string path) {
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            string[] rows={
                "volume="+Volume,"ledStyle="+LedStyle,"relay="+Mix[0],"paper="+Mix[1],"pulse="+Mix[2],
                "pictures="+Pictures,"rate="+Rate,"braille="+B(Braille),"hints="+B(Hints),"status="+B(Alerts),
                "focus="+B(Show),"hold="+B(Hold),"actions="+B(ActionSpeech),"conversation="+B(SpeechBubbles),"whole="+B(Whole),"pinned="+B(Pinned),"angles="+B(Angles)};
            // Close the new file before replacing. Preserve the existing settings if writing fails.
            var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            try {
                using(stream)
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false))) {
                    foreach(string s in rows)writer.WriteLine(s);
                }
                if(File.Exists(path))File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally {
                if(File.Exists(temp))File.Delete(temp);
            }
        }
    }
}
