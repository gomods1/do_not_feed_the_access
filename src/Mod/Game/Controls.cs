using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
namespace DoNotFeedTheAccess {
    internal static class Controls {
        static readonly Dictionary<Type,Dictionary<string,MethodInfo>> callbacks=new Dictionary<Type,Dictionary<string,MethodInfo>>();
        static readonly Dictionary<Type,Dictionary<string,FieldInfo>> fields=new Dictionary<Type,Dictionary<string,FieldInfo>>();
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        public static T Field<T>(object source,string name) {
            if(source==null)return default(T);
            Type t=source.GetType();
            Dictionary<string,FieldInfo> map;
            if(!fields.TryGetValue(t,out map))fields[t]=map=new Dictionary<string,FieldInfo>();
            FieldInfo f;
            if(!map.TryGetValue(name,out f)) {
                map[name]=f=t.GetField(name,Flags);
                if(f==null)Log.Info("Missing field "+t.Name+"."+name);
            }
            if(f==null)return default(T);
            object o=f.GetValue(source);
            return o is T?(T)o:default(T);
        }
        public static MethodInfo Method(Behaviour b,string name) {
            Type t=b.GetType();
            Dictionary<string,MethodInfo> map;
            if(!callbacks.TryGetValue(t,out map))callbacks[t]=map=new Dictionary<string,MethodInfo>();
            MethodInfo m;
            if(!map.TryGetValue(name,out m))map[name]=m=t.GetMethod(name,Flags,null,Type.EmptyTypes,null);
            return m;
        }
        public static bool Invoke(Behaviour b,string name) {
            if(!b)return false;
            MethodInfo m=Method(b,name);
            if(m==null)return false;
            m.Invoke(b,null);return true;
        }
        public static bool Enabled(Behaviour b) {
            if(!b || !b.gameObject.activeInHierarchy || !b.enabled)return false;
            Collider c=b.GetComponent<Collider>();
            return !c || c.enabled;
        }
        public static bool Click(Behaviour b,int button) {
            if(!Enabled(b))return false;
            try {
                Hooks.Button=button;
                Hooks.Pressing=true;
                Invoke(b,"OnMouseDown");
                if(!Enabled(b))return true;
                if(Method(b,"OnMouseOver")!=null)Invoke(b,"OnMouseOver");
                Hooks.Pressing=false;
                if(!Enabled(b))return true;
                bool ok=Invoke(b,"OnMouseOver");
                if(Enabled(b))ok=Invoke(b,"OnMouseUp")||ok;
                if(Enabled(b))ok=Invoke(b,"OnMouseUpAsButton")||ok;
                return ok;
            } finally {Hooks.Button=-1;Hooks.Pressing=false;}
        }
    }

    public sealed partial class Access {
        static readonly Dictionary<string,GameObject> roots=new Dictionary<string,GameObject>();
        static GameObject Get(string name) {
            GameObject g;
            if(!roots.TryGetValue(name,out g) || !g) {
#if TEST
                long findStart=Timings.Start();
#endif
                g=GameObject.Find(name);
#if TEST
                Timings.Find(name,g!=null,findStart);
#endif
                if(g)roots[name]=g;
            }
            return g;
        }
        static bool On(GameObject g) {return g && g.activeInHierarchy;}
        static bool On(string name){return On(Get(name));}
        static GameObject Child(GameObject g,string path) {
            if(!g)return null;
            var t=g.transform.Find(path);
            return t?t.gameObject:null;
        }
        static T Part<T>(GameObject g) where T:Component {return g?g.GetComponent<T>():null;}
        static T Part<T>(string name) where T:Component {return Part<T>(Get(name));}
        static string TextOf(GameObject g) {
            if(!On(g))return "";
            TMP_Text t=g.GetComponent<TMP_Text>();
            if(t && t.enabled)return Clean(Rendered(t));
            TextMesh mesh=g.GetComponent<TextMesh>();
            return mesh?Clean(mesh.text):"";
        }
        static string Label(string name){return TextOf(Get(name));}
        static string Label(GameObject g,string path){return TextOf(Child(g,path));}
        static string SpriteOf(GameObject g) {
            var s=Part<SpriteRenderer>(g);
            return s && s.sprite?s.sprite.name:"";
        }
        static void Click(Behaviour b) {if(!Controls.Click(b,0))Say(L("unavailable"));}
        static Row Button(View view,Behaviour b,string label) {
            return Button(view,b,b?b.name:"",label);
        }
        static Row Button(View view,Behaviour b,string id,string label) {
            if(!b || !b.gameObject.activeInHierarchy || string.IsNullOrEmpty(label))return new Row(id,"","",null);
            return view.Add(id,label,delegate{Click(b);}).At(b).Lock(!Controls.Enabled(b));
        }
    }
}
