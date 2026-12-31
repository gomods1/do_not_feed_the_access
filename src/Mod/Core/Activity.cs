using System;
using System.Collections.Generic;
namespace DoNotFeedTheAccess {
    // Sample all lamps together. A shared audio cooldown must never cause
    // the second lamp on a frame to be mistaken for an unavailable device.
    internal sealed class Activity {
        sealed class Lamp {
            public bool Lit;
            public float RepeatAfter;
        }
        readonly Dictionary<string,Lamp> lamps=new Dictionary<string,Lamp>();
        readonly Queue<string> pending=new Queue<string>();
        internal void Clear() {
            lamps.Clear();
            pending.Clear();
        }
        internal void StopSounds() {pending.Clear();}
        internal bool Observe(string id,bool lit,bool eligible,float now) {
            Lamp previous;
            if(!lamps.TryGetValue(id,out previous)) {
                lamps[id]=new Lamp{Lit=lit};
                return false;
            }
            if(previous.Lit==lit)return false;
            previous.Lit=lit;
            if(!lit || !eligible || now<previous.RepeatAfter)return false;
            previous.RepeatAfter=now+1;
            if(!pending.Contains(id))pending.Enqueue(id);
            return true;
        }
        internal string Take() {
            while(pending.Count>0) {
                string id=pending.Dequeue();
                if(lamps[id].Lit)return id;
            }
            return null;
        }
    }
    // What to say about the lamps. Every cage that starts flashing is named
    // once, also when several start together or the player is elsewhere.
    internal sealed class Flashes {
        // The time a lamp went out, or -1 while it is lit. The game can drop
        // a lamp for a frame, so a short gap is the same flash.
        readonly Dictionary<string,float> known=new Dictionary<string,float>();
        internal readonly List<string> Unsaid=new List<string>();
        // When each flash the player has not looked at began.
        readonly Dictionary<string,float> unseen=new Dictionary<string,float>();
        internal void Clear() {known.Clear();Unsaid.Clear();unseen.Clear();}
        // Told means the player is watching that cage. True for a new line.
        internal bool Update(string id,bool lit,bool told,float now) {
            float gone;
            bool seen=known.TryGetValue(id,out gone);
            if(!lit) {
                if(seen && gone<0)known[id]=now;
                else if(seen && now-gone>1.2f){known.Remove(id);unseen.Remove(id);}
                return false;
            }
            if(seen && gone>=0 && now-gone>1.2f)seen=false;
            known[id]=-1;
            if(told) {Unsaid.Remove(id);unseen.Remove(id);return false;}
            if(!seen)unseen[id]=now;
            if(seen || Unsaid.Contains(id))return false;
            Unsaid.Add(id);
            return true;
        }
        // The newest flash the player has not looked at, the one announced
        // last. After those, go round the list. The cage the player is on
        // only counts when asked for.
        internal string Next(IList<string> order,string from,bool same) {
            string newest=null;
            float start=0,gone;
            foreach(string id in order) {
                float began;
                if(!unseen.TryGetValue(id,out began) || !known.TryGetValue(id,out gone) || gone>=0 || (!same && id==from))continue;
                if(newest==null || began>start){newest=id;start=began;}
            }
            if(newest!=null) {
                unseen.Remove(newest);
                return newest;
            }
            int at=order.IndexOf(from);
            for(int i=1;i<=order.Count;i++) {
                string id=order[(at+i)%order.Count];
                if((same || id!=from) && known.TryGetValue(id,out gone) && gone<0)return id;
            }
            return null;
        }
    }
    // Speech bubbles are only drawn over the enlarged picture. With both
    // angles of a cage joined, enlarge the one where somebody speaks.
    internal sealed class Follow {
        float last=-100;
        // People at both angles can sing the same song. A line heard here is
        // no reason to go and hear it there.
        readonly Dictionary<string,float> heard=new Dictionary<string,float>();
        internal void Reset() {last=-100;heard.Clear();}
        // The player chose this angle. Leave it alone for a while, unless a
        // conversation begins and ends here first.
        internal void Hold(float now) {last=now+20;}
        // Never leave in the pause between two lines of a conversation.
        internal bool Turn(string here,string there,float now) {
            if(here!="") {last=now;heard[here]=now;return false;}
            float at;
            return there!="" && now-last>=1.2f && (!heard.TryGetValue(there,out at) || now-at>60);
        }
    }
    // Something the player keeps. The first look after loading is silent.
    internal sealed class Held {
        HashSet<string> known;
        public void Clear(){known=null;}
        public List<string> Update(IEnumerable<string> now) {
            var fresh=new List<string>();
            var next=new HashSet<string>(now);
            if(known!=null)foreach(string s in next)if(!known.Contains(s))fresh.Add(s);
            known=next;
            return fresh;
        }
    }
}
