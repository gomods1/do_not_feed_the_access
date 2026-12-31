using System;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        View Ending() {
            if(main.endingGame) {
                var final=Part<EndController>("endingGame");
                if(!final)return new View("wait",L("loading"));
                string step=Controls.Field<string>(final,"mustShowEndingTextStatus");
                if(!string.IsNullOrEmpty(step)) {
                    if(step!="toBlack6")return new View("end.fade",L("transition"));
                    string result=Clean(Label("endingTextHeader2")+" "+Label("endingText2"));
                    var v=new View("epilogue",result);
                    v.Description=L("ad.result");
                    v.Add("done",L("backMain"),delegate{
                        if(Controls.Field<string>(final,"mustShowEndingTextStatus")=="toBlack6")
                            Hooks.epilogueFrame=Time.frameCount;
                    }).More(result);
                    return v;
                }
                if(Controls.Field<bool>(final,"showEnd") || Mathf.Abs(final.transform.position.x)>1)
                    return EndWait(final);
                return Gallery(final);
            }
            if(main.@object && main.@object.preEnding) {
                var stage=Part<EndController>("endingGame");
                if(stage && stage.preEnd=="finalBueno" && Controls.Field<string>(stage,"preEndStatus")=="8")
                    return new View("end.blur",L("transition")){Description=L("ad.elixir")};
            }
            var button=Part<unsuscribeOkInterface>("endClubButton");
            var art=Part<SpriteRenderer>("endClubImage");
            if(button && On(button.gameObject) && art && art.enabled && On(art.gameObject) &&
                button.transform.parent && Mathf.Abs(button.transform.parent.localPosition.y)<180 && Label("endClubText")!="") {
                var v=new View("end.message",L("clubMessage"));
                v.Message=Label("endClubText");
                var fbi=Part<SpriteRenderer>("endClubImageFbi");
                v.Description=L(fbi && fbi.sprite==art.sprite?"ad.endAgency":"ad.endClub");
                Button(v,button,"ok",L("accept")).More(v.Message,v.Description);
                return v;
            }
            var remove=Part<UninstallController>(Panel("uninstallContainer"));
            if(remove && On(remove.gameObject) && remove.isActive && !remove.uninstallCompleted) {
                var v=new View("uninstall",L("removing"));
                v.Message=Label("uninstallinstalling");
                v.Description=L("ad.removing");
                return v;
            }
            return null;
        }
        View EndWait(EndController final) {
            var v=new View("end.wait",L("endGame"));
            if(final.selectedEnd=="healthPreFbi" || final.selectedEnd=="healthPostFbi")
                v.Description=L("ad.healthFade");
            return v;
        }
        View Gallery(EndController final) {
            var pictures=Get("endingContainer");
            var buttons=Get("endingContainerButtons");
            int selected=Controls.Field<int>(final,"lastSelected");
            if(!pictures || !buttons || selected<0 || selected>=pictures.transform.childCount)
                return EndWait(final);
            int count=buttons.transform.childCount;
            // The first button releases the game's pointer after the fade.
            // Until then even the first directional action is unavailable.
            if(count==0 || !On("mouse"))return EndWait(final);
            var pic=pictures.transform.GetChild(selected).gameObject;
            var v=new View("gallery."+selected,L("frame",selected+1,count));
            v.Reading=DisplayPage(Get("endingTextEnd"));
            v.Description=Illustration("final",pic);
            v.Help="helpEnd";
            v.Group=L("frames");
            v.Preferred="picture";
            var current=v.Add("picture",L("readFrame"),delegate{
                ReadPage(v.Reading+"\n"+v.Description,false);
            }).More(v.Reading,v.Description);
            if(count>1)current.Value(delegate(int d){
                var item=buttons.transform.GetChild((selected+d+count)%count).GetComponent<endButton>();
                if(!Controls.Enabled(item) || item.transform.localScale.x<.1f){Say(L("unavailable"));return;}
                Click(item);
            });
            for(int i=0;i<count;i++){
                var item=buttons.transform.GetChild(i).GetComponent<endButton>();
                if(!item || i==selected || !On(item.gameObject))continue;
                int index=i;
                string label=L("frame",index+1,count);
                Button(v,item,"frame"+index,label).Lock(item.transform.localScale.x<.1f);
            }
            v.Group=L("finish");
            var last=Part<endButtonShowEndText>("endingBackShowEndText");
            var back=Part<endButtonBack>("endingBack");
            string done=Label("endingBackText");
            if(last && On(last.gameObject)) {
                Button(v,last,"epilogue",done!=""?done:L("continue"));
            } else if(back && On(back.gameObject)) {
                v.Add("finish",done!=""?done:L("backMain"),delegate{
                    Ask(L("backMain"),delegate{Click(back);});
                }).At(back).Lock(!Controls.Enabled(back));
            }
            return v;
        }
    }
}
