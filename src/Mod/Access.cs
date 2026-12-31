using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace DoNotFeedTheAccess {
    public sealed partial class Access:MonoBehaviour {
        string scene="";
        float entered, nextScan, nextError;
        bool active;
        internal void Initialize() {
            Log.Info("Loaded. Unity "+Application.unityVersion);
            Words.Load();
            LoadActions();
            ReadOptions();
            Speech.Start(Log.Dir);
            Cues.Start();
            Say(L("startup"));
#if TEST
            Application.runInBackground=true;
            Application.targetFrameRate=60;
#endif
            active=true;
        }
        internal bool Owns(string key) {
            if(!active)return false;
            if(overlay!="")return true;
            return key=="return" || key=="escape" || key=="tab";
        }
        void LateUpdate() {
            if(!active)return;
            try {
#if TEST
                long frameStart=Timings.Start();
#endif
                float now=Time.realtimeSinceStartup;
                if(scene!=SceneManager.GetActiveScene().name) {
                    scene=SceneManager.GetActiveScene().name;
                    entered=now;
                    Reset();
                    Log.Info("Scene "+scene);
                }
                FollowSpeech();
                if(now>=nextScan) {
                    nextScan=now+.16f;
#if TEST
                    long scanStart=Timings.Start();
#endif
                    Words.Sync();
                    Scan();
#if TEST
                    Timings.Scan(scanStart);
#endif
                }
                TravelToLight();
                if(Application.isFocused)InputFrame();
                else held=KeyCode.None;
                ObserveLamps();
                ObserveCard();
                ObserveClip();
                Drain();
#if TEST
                Timings.Frame(frameStart);
                Probe();
#endif
            } catch(Exception e) {
                if(Time.realtimeSinceStartup>=nextError) {
                    Log.Info("Update error "+e);nextError=Time.realtimeSinceStartup+2;
                }
            }
        }
        void OnApplicationQuit() {Cues.Stop();Speech.Stop();Log.Info("Shutdown");}
    }
}
