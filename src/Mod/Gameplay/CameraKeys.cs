using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        string cameraDigits="";
        bool CameraKeysActive() {
            if(view==null || scene!="MainScene" || !main.@object || main.@object.menuOpen)return false;
            return overlay=="number" || (overlay=="" && (view.Id=="monitor" || view.Id.StartsWith("feed.")));
        }
        static string CameraInput() {
            for(int i=0;i<10;i++)
                if(Input.GetKeyDown(KeyCode.Alpha0+i) || Input.GetKeyDown(KeyCode.Keypad0+i))return i.ToString();
            return "";
        }
        bool CameraKey(string key) {
            if(key=="back" && overlay=="number" && cameraDigits.Length>1) {
                cameraDigits=cameraDigits.Substring(0,cameraDigits.Length-1);
                Scan();
                return true;
            }
            if(key.Length!=1 || key[0]<'0' || key[0]>'9')return false;
            CancelReading();
            // No typing timeout. A pause after the first digit must never
            // turn an intended two-digit number into a different choice.
            cameraDigits=overlay=="number" && cameraDigits.Length==1 && cameraDigits!="0"?cameraDigits+key:key;
            if(overlay=="") {
                positions.Remove("number");
                SetOverlay("number");
            }
            Scan();
            return true;
        }
        View CameraPicker(View raw) {
            var v=new View("number",L("cameraNumber",cameraDigits));
            v.Help="helpNumber";
            v.Back=delegate{SetOverlay("");};
            v.Group=L("feeds");
            // Rebuild using this scan's real controls. A clip can start
            // recording, or a cell can go away while the list is open.
            if(liveFeeds!=null)foreach(var f in liveFeeds) {
                if(f.Index.ToString()!=cameraDigits)continue;
                if(Enlarged(f)) {
                    v.Add(f.Id,Join(f.Summary,L("currentCamera")),delegate{
                        request="scene";
                        SetOverlay("");
                    }).More(raw.Description);
                    continue;
                }
                var item=raw.Find(f.Id);
                if(item==null)continue;
                var r=v.Add(item.Id,item.Label,delegate{
                    if(item.Disabled || !Controls.Enabled(item.Target)) {Say(L("unavailable"));return;}
                    positions["monitor"]=item.Id;
                    SetOverlay("");
                    item.Do();
                }).At(item.Target).Value(item.Adjust).More(Pictures(f,"")).More(L("pinHint"));
                r.Disabled=item.Disabled;
            }
            if(v.Rows.Count==0)v.Message=L("noCamera",cameraDigits);
            return v;
        }
    }
}
