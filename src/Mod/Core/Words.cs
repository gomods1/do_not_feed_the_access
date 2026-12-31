using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
namespace DoNotFeedTheAccess {
    internal static class Words {
        static readonly Dictionary<string,string[]> table=new Dictionary<string,string[]>();
        static readonly HashSet<string> warned=new HashSet<string>();
        static readonly string[] langs={"en","es","ru","ch","ge","ko"};
        static int language;
        public static string Language {get {return langs[language];}}
        public static void Load() {
#if TEST
            table.Clear();warned.Clear();
#endif
            foreach(string path in Directory.GetFiles(Path.Combine(Log.Dir,"Locale"),"*.txt")) {
                foreach(string line in File.ReadAllLines(path,Encoding.UTF8)) {
                    if(line.Trim().Length==0 || line.StartsWith("#"))continue;
                    string[] parts=line.Split('|');
                    if(parts.Length<2 || table.ContainsKey(parts[0])) {Log.Info("Invalid table row "+parts[0]);continue;}
                    table[parts[0]]=parts;
                }
            }
            Sync();
            Log.Info("Loaded "+table.Count+" strings for "+Language);
        }
        public static bool Sync() {
#if TEST
            string lang=TestPrefs.GetString("lang","en");
#else
            string lang=PlayerPrefs.GetString("lang","en");
#endif
            int old=language;
            language=Math.Max(0,Array.IndexOf(langs,lang));
            return old!=language;
        }
        public static bool Has(string key){return table.ContainsKey(key);}
        public static string Get(string key,params object[] args) {
            if(string.IsNullOrEmpty(key))return "";
            string[] row;
            if(!table.TryGetValue(key,out row)){
                if(warned.Add(key))Log.Info("Missing label "+key);
                return "";
            }
            int i=language+1;
            if(i>=row.Length || string.IsNullOrEmpty(row[i])) {
                if(warned.Add(key+"."+Language))Log.Info("Fallback "+key+" "+Language);
                i=1;
            }
            return args.Length==0?row[i]:string.Format(row[i],args);
        }
        // The story also uses angle brackets for literal people and places.
        // Strip only formatting supported by the game's rich-text renderer.
        static readonly Regex tags=new Regex(@"<(?:/?(?:i|b|s|u|size|color|link|align|sprite|font|alpha|style|sub|sup|pos|voffset|cspace|mspace|indent|mark|width|margin|line-height|nobr|smallcaps|uppercase|lowercase|material|quad|noparse)(?=[=\s/>])[^<>\r\n]{0,160}|#[a-f0-9]{3,8})>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex brackets=new Regex(@"<([^<>\r\n]{1,120})>");
        static readonly Regex breaks=new Regex(@"<(?:br|space)\s*(?:=[^<>\r\n]+)?/?>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex keys=new Regex(@"(?:\b\w+_\w+~)|(?:\{\d+\})|(?:%[sd])");
        static readonly Regex spaces=new Regex(@"\s+");
        // A spoken name should travel with its title. Explicit paragraph
        // boundaries still win, including after an abbreviated honorific.
        static readonly Regex sentences=new Regex(
            @"[\n\r]+|(?<=[.!?])(?<!\b(?:Mr|Mrs|Ms|Dr|Dra|Prof|Sr|Sra|Srta|Sres|Hr|Fr)\.)\s+|(?<=[。！？])\s*",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly char[] placeholders={'_','{','%'};
        // All readers iterate the returned array. Keep a bounded set of
        // short, repeated focus details across snapshots of the same view.
        static readonly Dictionary<string,string[]> details=new Dictionary<string,string[]>();
        static readonly string[] empty=new string[0];
        // Use on prices and amounts in letters. Both 50$ and -$90 occur.
        // A reader may skip either sign at low punctuation levels.
        static readonly Regex prices=new Regex(@"(?<minus>[-−])?(?:\$[ \u00a0]*(?<amount>\d+(?:[.,]\d+)*)|(?<amount>\d+(?:[.,]\d+)*)[ \u00a0]*\$)");
        public static string Price(string value) {
            if(string.IsNullOrEmpty(value) || value.IndexOf('$')<0)return value;
            return prices.Replace(value,delegate(Match item){
                string amount=item.Groups["amount"].Value;
                return Currency(item.Groups["minus"].Success?"-"+amount:amount);
            });
        }
        public static string Currency(object raw) {
            if(raw==null)return "";
            string value=raw.ToString().Trim();
            if(value.Length==0)return "";
            bool negative=value[0]=='-' || value[0]=='−';
            if(negative)value=value.Substring(1);
            string full=value=="1"?Get("oneDollar"):Get("money",value);
            return negative?Get("negative",full):full;
        }
        public static string Effect(object raw) {
            if(raw==null)return "";
            string value=raw.ToString().Trim();
            if(value.Length==0 || value=="0")return value;
            bool minus=value[0]=='-' || value[0]=='−';
            if(minus || value[0]=='+')value=value.Substring(1);
            return Get(minus?"negative":"positive",value);
        }
        public static string Clean(string text) {
            if(string.IsNullOrEmpty(text))return "";
            if(text.IndexOf('<')>=0) {
                text=tags.Replace(breaks.Replace(text," "),"");
                text=brackets.Replace(text,"$1");
            }
            if(text.IndexOf('\\')>=0)text=text.Replace("\\n"," ");
            if(text.IndexOf('\u200b')>=0)text=text.Replace("\u200b","");
            if(text.IndexOf('\u00ad')>=0)text=text.Replace("\u00ad","");
            if(text.IndexOf('&')>=0)text=text.Replace("&amp;","&");
            if(text.IndexOfAny(placeholders)>=0)text=keys.Replace(text,"");
            for(int i=0;i<text.Length;i++) {
                char c=text[i];
                if(c==' '?i==0 || i==text.Length-1 || text[i-1]==' ':char.IsWhiteSpace(c)) {
                    text=spaces.Replace(text," ").Trim();
                    break;
                }
            }
            if(text=="n/d" || text=="New Text" || text=="TextMeshPro" || text=="-")return "";
            return text;
        }
        public static string[] Lines(string s) {
            if(string.IsNullOrEmpty(s))return empty;
            string[] result;
            if(s.Length<=640 && details.TryGetValue(s,out result))return result;
            List<string> l=new List<string>();
            foreach(string p in sentences.Split(s)) {
                string v=Clean(p);
                if(v.Length!=0) l.Add(v);
            }
            result=l.ToArray();
            if(s.Length<=640) {
                if(details.Count>=512)details.Clear();
                details[s]=result;
            }
            return result;
        }
        // Preserve the author's paragraph breaks for manual review. Keep
        // long sentences navigable even when there's no punctuation.
        static readonly Regex paragraphs=new Regex(@"<br\s*/?>|\\n",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        // A missing font glyph can turn an entire foreign byline into
        // squares. Recover only letters that match the rendered slots.
        public static string Byline(string visible,string original) {
            if(string.IsNullOrEmpty(visible) || visible.IndexOf('□')<0 || string.IsNullOrEmpty(original))return visible;
            string source=Clean(original);
            if(source.Length!=visible.Length)return visible;
            for(int i=0;i<source.Length;i++) {
                if(visible[i]==source[i])continue;
                if(visible[i]!='□' || source[i]<128 || !char.IsLetter(source[i]))return visible;
            }
            return source;
        }
        // The ellipsis rendered by the game's mail font can itself be
        // a missing glyph. Match only a full, already substituted label
        // from the same field. Preserve percentages in shop subjects.
        public static string MailLabel(string visible,string original) {
            if(string.IsNullOrEmpty(original) || original.IndexOf('{')>=0 ||
               original.IndexOf('}')>=0 || original.IndexOf('□')>=0)return visible;
            if(!string.IsNullOrEmpty(visible) && !visible.EndsWith("…") &&
               !visible.EndsWith("...") && !visible.EndsWith("□"))return visible;
            string value=Clean(original);
            string prefix=(visible??"").TrimEnd('…','.','□').TrimEnd();
            if(value.Length<=prefix.Length || !value.StartsWith(prefix,StringComparison.Ordinal))return visible;
            return value;
        }
        public static string FoodOffer(string offer,string printed) {
            if(offer=="2x1")return Get("twoForOne");
            if(offer=="33" || offer=="50")return Get("discountOff",offer);
            return printed;
        }
        public static string MailKeys(string mailId) {
            switch(mailId) {
                case "rightMonitor":return Get("keys.pin",Get("tools"),Get("pinThis"),Get("swap"));
                case "recAvailable":return Get("keys.addon",Get("tools"),Get("record"));
                case "nightVisionAvailable":return Get("keys.addon",Get("tools"),Get("night"));
                case "multicamAvailable":return Get("keys.angle",Get("tools"));
            }
            return "";
        }
        public static string OfferLetter(string mailId,string text) {
            if(string.IsNullOrEmpty(text) || (mailId!="marketOffer2x1" && mailId!="fastfoodOffer2x1"))return text;
            // The Korean supermarket letter asks for a discount token
            // that the game only sets on percentage offers.
            string value=Get("twoForOne");
            return text.Replace("2x1",value).Replace("2für1",value).Replace("!discount",value);
        }

        // Work from the actual TMP character styles. Nested tags and
        // page breaks can leave a strike active across several lines.
        internal sealed class StyledDocument {
            readonly StringBuilder span=new StringBuilder(), body=new StringBuilder();
            string style="";
            public void Add(char c,bool crossed,bool red) {
                string key=crossed?"crossed":red?"redText":"";
                if(key!=style || c=='\r' || c=='\n')Flush();
                style=key;
                if(c!='\r' && c!='\n')span.Append(c);
            }
            void Flush() {
                if(span.Length==0)return;
                string part=Clean(span.ToString());
                span.Length=0;
                if(part=="")return;
                foreach(string sentence in Lines(part)) {
                    if(body.Length>0)body.Append('\n');
                    body.Append(style==""?sentence:Get(style,sentence));
                }
            }
            public string Finish(bool amounts) {
                Flush();
                return Document(body.ToString(),amounts);
            }
        }
        public static string Document(string raw,bool amounts=false) {
            if(string.IsNullOrEmpty(raw))return "";
            string text=paragraphs.Replace(raw,"\n");
            if(amounts)text=Price(text);
            int limit=Whole?int.MaxValue:Language=="ch"?52:Language=="ko"?80:128;
            return string.Join("\n",new List<string>(Phrases(text,limit)).ToArray());
        }
        // Text already on screen can go to the reader in one piece. A line
        // the author left open still needs a pause before the next one.
        public static bool Whole;
        internal static string Flow(string text) {
            var b=new StringBuilder();
            foreach(string line in Lines(text)) {
                if(b.Length>0) {
                    bool closed=".?!。！？:：…,;，；、".IndexOf(b[b.Length-1])>=0;
                    b.Append(closed?" ":Language=="ch"?"。":". ");
                }
                b.Append(line);
            }
            return b.ToString();
        }
        // Keep only a short phrase in the reader's queue at a time.
        // Never split a surrogate pair.
        static readonly char[] clauseBreaks={',',';',':','，','；','：','、'};
        internal static IEnumerable<string> Phrases(string text,int limit) {
            limit=Math.Max(2,limit);
            foreach(string line in Lines(text)) {
                int start=0;
                while(line.Length-start>limit) {
                    // Leave room for a final phrase instead of a lone word.
                    int end=Math.Min(start+limit,line.Length-Math.Min(limit/5,20));
                    int window=Math.Max(1,(end-start)*3/5);
                    int split=line.LastIndexOfAny(clauseBreaks,end-1,window)+1;
                    if(split<=start)split=line.LastIndexOf(' ',end,window);
                    if(split<=start)split=start+limit;
                    if(char.IsHighSurrogate(line[split-1]))split--;
                    yield return line.Substring(start,split-start).Trim();
                    start=split;
                    while(start<line.Length && line[start]==' ')start++;
                }
                if(start<line.Length)yield return line.Substring(start);
            }
        }
    }
    public sealed partial class Access {
        static string L(string key,params object[] args) {return Words.Get(key,args);}
        static string Clean(string s){return Words.Clean(s);}
        static string Join(params string[] values) {
            var b=new StringBuilder();
            foreach(string s in values) {
                string v=Clean(s);
                if(v.Length==0)continue;
                if(b.Length>0) {
                    bool stop=".?!。！？:：…".IndexOf(b[b.Length-1])>=0;
                    if(Words.Language=="ch") {
                        if(!stop)b.Append('。');
                        else if(b[b.Length-1]=='.')b.Append(' ');
                    } else b.Append(stop?" ":". ");
                }
                b.Append(v);
            }
            return b.ToString();
        }
    }
}
