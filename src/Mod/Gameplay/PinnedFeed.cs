using System;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static bool Snow(string panel) {
            var snow=Part<SpriteRenderer>(Panel(panel));
            return snow && On(snow.gameObject) && snow.enabled && snow.color.a>.1f &&
                snow.sprite && snow.sprite.name!="none";
        }
        // The thumbnail panel. main.addText draws speech bubbles for the
        // enlarged feed only, so this picture never has any dialogue.
        static View ReadPinned(List<Feed> list) {
            var f=list.Find(delegate(Feed x){return x.InThumbnail;});
            // An enlarged cage already has both of its angles.
            if(f==null || (f.Other!=null && Enlarged(f)))return null;
            var v=new View(f.ViewId,f.Name);
            v.Tuning=!CameraOf(f) || Snow("noiseTvSmall");
            if(v.Tuning)return v;
            var pictures=Pictures(f,"");
            v.Description=Join(pictures);
            if(f.Other!=null)v.Scenes=pictures;
            CageActions(v,f);
            foreach(var a in f.Angles) {
                string clock,plate,text;
                if(a.Waiting || a.Lost)text=Label(a.Scene,a.Lost?"tplEndCamera(Clone)":"tplwaitingCamText");
                else {
                    text=VisibleSigns(v,a,CameraOf(a),out clock,out plate);
                    text=Join(text,plate);
                }
                if(text!=v.DisplayText)v.DisplayText=Join(v.DisplayText,text);
            }
            // The betting ticker never stops. Beside another camera it would
            // fill every gap, so it is only in the details of this row.
            if(f.Key!="youBetYourLife.A")v.Message=v.DisplayText;
            return v;
        }
    }
}
