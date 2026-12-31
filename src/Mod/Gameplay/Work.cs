using System;
using System.Collections;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string PostedPay(object raw) {
            if(raw==null)return "";
            string pay=raw.ToString();
            if(pay.IndexOf('%')>=0)pay=TextController.replaceText(pay,null,null);
            int value;
            return int.TryParse(pay,out value)?Words.Currency(value):"";
        }
        static bool GreyNotice(workInterface entry) {
            var art=entry.GetComponent<SpriteRenderer>();
            if(!art || !art.enabled || !art.sprite)return false;
            return (entry.gray!=null && Array.IndexOf(entry.gray,art.sprite)>=0) ||
                   (entry.grayStatic!=null && Array.IndexOf(entry.grayStatic,art.sprite)>=0);
        }
        void Jobs(View v,WorksController work) {
            v.Group=L("jobs");
            int i=0;
            foreach(var entry in work.GetComponentsInChildren<workInterface>()) {
                Hashtable d=entry.workData;
                if(d==null)continue;
                int from=Convert.ToInt32(d["timeFrom"]),to=Convert.ToInt32(d["timeTo"]);
                int length=Convert.ToInt32(d["workingHours"]);
                string hours=length==1?L("oneHour"):L("hours",length);
                string condition=GameWord(d["conditionText"]);
                bool grey=GreyNotice(entry);
                string state=Controls.Field<bool>(entry,"imDisable")?L("fired"):
                    !Schedule.Open(from,to,main.hour)?L("jobClosed"):
                    grey?L("jobLater"):"";
                string label=Join(GameWord(d["name"]),state,PostedPay(d["payment"]),hours,Schedule.Hours(from,to));
                // A grey notice can still be opened to read its terms.
                Button(v,entry,"job"+(++i),label).BoundTo(d).More(condition,GameWord(d["description"]));
            }
        }
        View Job() {
            var work=main.@object.worksControllerComponent;
            var entry=Controls.Field<workInterface>(work,"wi");
            var data=Controls.Field<Hashtable>(work,"selectedWork");
            var v=new View("job",Label("workInfoTitle"));
            v.Preferred="back";
            var accept=Part<workButtonInterface>("workInfoAccept");
            var time=Part<TMPro.TMP_Text>("workInfoHour");
            var description=Part<TMPro.TMP_Text>("workInfoDescription");
            bool ready=Controls.Enabled(accept);
            bool fired=On("workInfoFired");
            bool closed=time && time.color.r>.9f && time.color.g<.1f;
            bool requirement=description && !string.IsNullOrEmpty(description.text) &&
                description.text.IndexOf("<color=\"red\">",StringComparison.OrdinalIgnoreCase)>=0;
            string detail=Labels("workInfo","Description","Money","Time","Hour","Condition");
            string state=fired?L("fired"):ready?"":requirement?L("jobRequirement"):closed?L("jobClosed"):L("jobLater");
            v.Back=delegate{Click(Part<workButtonInterface>(On("workInfoCloseFired")?"workInfoCloseFired":"workInfoClose"));};
            var back=v.Add("back",L("back"),v.Back);
            // The game computes the time gate only when opening an offer.
            // At a boundary, offer a deliberate close and reopen using the
            // same notice. Never infer eligibility or accept on refresh.
            if(!fired && time && entry && data!=null && ReferenceEquals(entry.workData,data) &&
                Schedule.Open(Convert.ToInt32(data["timeFrom"]),Convert.ToInt32(data["timeTo"]),main.hour)==closed) {
                state=L("jobChanged");
                v.Message=Join(detail,state);
                v.Add("refresh",L("refreshJob"),delegate{
                    if(!work || !Controls.Enabled(entry) || !On("workInfo") || !ReferenceEquals(entry.workData,data) ||
                       !ReferenceEquals(Controls.Field<Hashtable>(work,"selectedWork"),data)){Say(L("gone"));return;}
                    work.hidePopUp();
                    work.setWork(data,entry);
                    request="take";
                }).BoundTo(data).More(v.Message);
            } else {
                v.Message=Join(detail,state);
                v.Add("take",L("takeJob"),delegate{Click(accept);}).At(accept).BoundTo(data).Lock(!ready).More(v.Message);
            }
            v.ChangeText=state;
            back.More(v.Message);
            return v;
        }
        View WorkResult() {
            var result=SingleMessage("workResult",L("workResult"),Label("workFeedbackText"),Part<workButtonInterface>("workFeedbackClose"));
            result.Description=Illustration("productArt",Get("workFeedbackImage"));
            return result;
        }
    }
}
