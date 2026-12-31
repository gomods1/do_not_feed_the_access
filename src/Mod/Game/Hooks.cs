using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace DoNotFeedTheAccess {
    // Input redirection is local to the synchronous callback on the focused component.
    public static class Hooks {
        internal static Access Instance;
        internal static int Button=-1;
        internal static bool Pressing;
        public static bool GetMouseButtonUp(int index) {
            return Button<0 ? Input.GetMouseButtonUp(index) : !Pressing && Button==index;
        }
        public static bool GetMouseButtonDown(int index) {
            return Button<0 ? Input.GetMouseButtonDown(index) : Pressing && Button==index;
        }
        public static bool GetMouseButton(int index) {
            return Button<0 ? Input.GetMouseButton(index) : Pressing && Button==index;
        }
        // Consumed only at the game's final click-to-continue prompt.
        internal static int epilogueFrame=-10;
        public static bool EpilogueClick(int button) {
            if(button==0 && Time.frameCount-epilogueFrame>=0 && Time.frameCount-epilogueFrame<=2) {
                epilogueFrame=-10;
                return true;
            }
            return Input.GetMouseButtonDown(button);
        }
        static bool usingKeyboard;
        static Vector3 lastPointer;
        internal static void KeyboardUsed() {
            usingKeyboard=true;
            lastPointer=Input.mousePosition;
        }
        public static Vector3 EdgeMouse() {
            Vector3 p=Input.mousePosition;
            if(usingKeyboard && Application.isFocused && (p-lastPointer).sqrMagnitude>4f)usingKeyboard=false;
            return usingKeyboard?new Vector3(Screen.width*.5f,Screen.height*.5f,0):p;
        }
        public static bool BoardArrow(KeyCode key) {return !Instance && Input.GetKey(key);}
        public static float DecisionStep(main game) {
            return Instance && Instance.HoldChoices?0f:game.getUnscaledDelta();
        }
        public static bool Shortcut(string key) {
            if (!Input.GetKeyDown(key)) return false;
            try {return !Instance || !Instance.Owns(key);}
            catch (Exception ex) {Log.Info("Shortcut "+ex);return true;}
        }
        public static void Boot() {
            try {
                if(Instance) return;
                Log.Init();
                var go=new GameObject("DoNotFeedTheAccess");
                UnityEngine.Object.DontDestroyOnLoad(go);
                Instance=go.AddComponent<Access>();
                Instance.Initialize();
            } catch(Exception ex){
                // A failed setup must leave the game's own controls available.
                Instance=null;
                Debug.LogError("Do Not Feed the Access startup: "+ex);Log.Info(ex.ToString());
                Cues.Stop();Speech.Stop();
            }
        }
#if TEST
        public static string TestSave(){return Path.Combine(Log.Dir,"sandbox");}
#endif
    }
    static class Log {
        internal static string Dir;
        static readonly object gate=new object();
        internal static void Init() {
            Dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"DoNotFeedTheAccess");
            Directory.CreateDirectory(Dir);
#if TEST
            Directory.CreateDirectory(Hooks.TestSave());
#endif
            File.WriteAllText(Path.Combine(Dir,"access.log"),"");
#if TEST
            File.WriteAllText(Path.Combine(Dir,"events.log"),"");
#endif
        }
        internal static void Info(string text) { Append("access.log",text); }
        internal static void Append(string name, string text) {
            try {
                lock(gate) File.AppendAllText(Path.Combine(Dir,name),DateTime.Now.ToString("HH:mm:ss.fff ")+text+Environment.NewLine);
            } catch {}
        }
    }
}
