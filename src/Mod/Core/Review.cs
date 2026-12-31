using System;
using System.Collections.Generic;
namespace DoNotFeedTheAccess {
    internal sealed class Review {
        internal readonly string Name;
        internal readonly List<string> Lines=new List<string>();
        internal int Cursor=-1;
        public Review(string name){Name=name;}
        public void Add(string s) {
            if(string.IsNullOrEmpty(s))return;
            Lines.Insert(0,s);
            if(Cursor>=0)Cursor++;
            if(Lines.Count>200)Lines.RemoveAt(200);
            Cursor=Math.Min(Cursor,Lines.Count-1);
        }
        public void Replace(IList<string> values,bool top,bool live=false) {
            bool change=Lines.Count!=values.Count;
            for(int i=0;!change && i<values.Count;i++)change=Lines[i]!=values[i];
            if(!change)return;
            // A lamp can change several times between two review commands.
            // Keep the slot in a live list, even if an earlier value ticks.
            // At the end, let Up read a new final value without a boundary.
            int next=top && values.Count>0?0:-1;
            if(live) {
                next=Math.Min(Cursor,values.Count-1);
                if(next>=0 && next==values.Count-1 && next<Lines.Count && values[next]!=Lines[next])
                    next=Math.Max(top?0:-1,next-1);
            }
            Lines.Clear();
            Lines.AddRange(values);
            Cursor=next;
        }
        public string Read(int step) {
            if(Lines.Count==0)return Words.Get("empty");
            int i=Cursor+step;
            Cursor=Math.Max(0,Math.Min(i,Lines.Count-1));
            if(i<0)return Words.Get("top",Lines[Cursor]);
            if(i>=Lines.Count)return Words.Get("bottom",Lines[Cursor]);
            return Lines[Cursor];
        }
    }
    public sealed partial class Access {
        readonly Review focus=new Review("details"), events=new Review("events"), story=new Review("story"), page=new Review("page"), status=new Review("status");
        Review current;
        string lastPicture="";
        // Keep exact text for comparisons against the game and expand
        // prices for every speech path, including dialogue and review.
        static void Say(string s) {Speech.Say(Words.Price(Clean(s)));}
        void Record(string line) {
            line=Clean(line);
            if(line.Length==0)return;
            events.Add(line);
#if TEST
            Log.Append("events.log",line);
#endif
        }
        void Announce(string line) {Record(line);Say(line);}
        void RememberStory(string line) {
            string[] parts=Words.Lines(line);
            for(int i=parts.Length-1;i>=0;i--)story.Add(parts[i]);
        }
        void ReviewKey(string key) {
            var all=new[]{focus,page,events,story,status};
            if(current==null)current=focus;
            if(key=="up" || key=="down") {
                ReviewLine(current.Read(key=="up"?1:-1));return;
            }
            int i=Array.IndexOf(all,current);
            for(int j=0;j<all.Length;j++) {
                i=(i+(key=="right"?1:-1)+all.Length)%all.Length;
                if(all[i].Lines.Count==0)continue;
                current=all[i];
                current.Cursor=-1;
                Manual(L("buffer",L(current.Name),current.Lines.Count));return;
            }
            Manual(L("empty"));
        }
    }
}
