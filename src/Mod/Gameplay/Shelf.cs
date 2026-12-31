using System;
using System.Collections;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string ItemPicture(string id) {
            return Words.Has("item."+id)?L("item."+id):"";
        }
        void Plant(View v) {
            var karma=Part<KarmaController>("karmaContainer");
            var picture=Part<SpriteRenderer>("karmaContainer");
            if(karma && picture && picture.enabled && picture.sprite && On(picture.gameObject) && karma.states!=null) {
                int i=Array.IndexOf(karma.states,picture.sprite);
                if(i>=0 && Words.Has("plant."+i)) {
                    string s=L("plant."+i);
                    v.Add("plant",L("plant"),delegate{Say(s);}).More(s);
                    v.Description=Join(v.Description,s);
                }
            }
        }
        void Shelf(View v) {
            var owner=Part<prizeController>("prizeHolder");
            var shelf=Get("prizeHolderItems");
            if(!owner || !shelf || owner.prizesList==null)return;
            v.Group=L("shelf");
            foreach(var item in shelf.GetComponentsInChildren<prizeInterface>()) {
                var sr=item.GetComponent<SpriteRenderer>();
                if(!sr || !sr.enabled || !sr.sprite || sr.color.a<.05f || !Controls.Enabled(item))continue;
                foreach(Hashtable data in owner.prizesList.Values) {
                    if(data==null || data["unityId"] as string!=item.name)continue;
                    var name=GameWord(data["name"]);
                    string pictureText=ItemPicture(item.name);
                    if(name=="")name=pictureText;
                    if(name!="")Button(v,item,"shelf."+item.name,name).More(pictureText,L("inspectGift"));
                    break;
                }
            }
        }
        View PrizePopup() {
            bool big=On("prizeHolderPopup");
            string prefix=big?"prizeHolderPopup":"itemInfoPopup";
            string title=Label(prefix+"Text"),body=Label(prefix+"Description");
            string price=big?Words.Price(Label(prefix+"Price")):"";
            var token=Controls.Field<Hashtable>(Part<prizeController>("prizeHolder"),"selectedPrize");
            string id=big && token!=null?token["unityId"] as string:"";
            var v=new View("gift."+id,title!=""?title:L("gift"));
            v.Message=Join(body,price);
            v.Description=big?ItemPicture(id):Illustration("gift",Get(prefix+"Image"));
            var close=Part<prizeButtonInterface>(prefix+(On(prefix+"CloseInfo")?"CloseInfo":"Close"));
            v.Preferred="close";
            v.Back=delegate{if(Controls.Enabled(close))Click(close);else Say(L("unavailable"));};
            v.Add("close",L("close"),v.Back).At(close).Lock(!Controls.Enabled(close)).More(body,v.Description);
            var sell=Part<prizeButtonInterface>(prefix+"Sell");
            if(big && On(prefix+"Sell")) {
                string sale=Join(title,price!=""?price:L("sell"));
                v.Add("sell",sale,delegate{Ask(sale,delegate{
                    if(Controls.Enabled(sell) && On(prefix) && Label(prefix+"Text")==title)Click(sell);
                    else Say(L("gone"));
                });}).At(sell).Lock(!Controls.Enabled(sell));
            }
            return v;
        }
    }
}
