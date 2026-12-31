using System;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string Stock(GameObject g) {
            var a=Part<shopAvailabilityInterface>(g);
            var s=Part<SpriteRenderer>(g);
            if(!a || !s || !s.enabled || !s.sprite)return "";
            return L(s.sprite==a.none?"outStock":s.sprite==a.low?"lowStock":"inStock");
        }
        View Store(BrowserController browser) {
            if(On("shopConfirmation")) {
                var msg=Get("shopConfirmation");
                var v=new View("orderComplete",L("app.Shop"));
                v.Message=Join(Label(msg,"shopPopUpText"),Words.Price(Label(msg,"shopPopUpBuyPrice")));
                v.Back=delegate{browser.hideItem();};
                v.Add("close",L("close"),v.Back);
                return v;
            }
            if(On("shopPopUp")) {
                var g=Get("shopPopUp");
                var v=new View("product",Label(g,"shopPopUpName"));
                v.Back=delegate{browser.hideItem();};
                v.Help="helpStore";
                string price=Words.Price(Label(g,"shopPopUpPrice"));
                string addr=Label(g,"shopPopUpAddress");
                string desc=Label(g,"shopPopUpDescription");
                string unavailable=Label(g,"shopPopUpNotAvailable");
                v.Description=Illustration("productArt",Child(g,"shopPopUpImage"));
                v.Message=Join(price,Stock(Child(g,"shopPopUpItemAvailability")),desc,unavailable);
                var choose=Part<shopChooseAddress>("shopPopUpAddressBg");
                Button(v,choose,"address",Join(L("deliverTo"),addr==""?L("empty"):addr)).Lock(!choose || !choose.available);
                var buy=Part<popUpBuyButton>("shopPopUpBuy");
                string confirm=Join(L("buyFor",price),v.Title,addr);
                v.Add("purchase",confirm,delegate{Ask(Join(confirm,Label("shopPreBuy")),delegate{Click(buy);});})
                    .At(buy).Lock(!Controls.Enabled(buy) || !Controls.Field<keywordInterface>(buy,"address"))
                    .More(unavailable,Label("shopPreBuy"),L("helpStore"));
                Passage(v,"description",desc,v.Description);
                v.Add("close",L("close"),v.Back);
                return v;
            }
            string section=Label(browser.gameObject,"BrowserBar/dirBar");
            var list=new View("shop."+section.GetHashCode(),L("app.Shop"));
            list.Help="helpStore";
            var root=Get("shopSections");
            list.Group=L("aisles");
            if(root)foreach(var entry in root.GetComponentsInChildren<shopSectionInterface>()) {
                string name=TextOf(entry.gameObject);
                if(section.EndsWith("/"+entry.sectionId))name=Join(name,L("selectedTab"));
                list.Add("category."+entry.sectionId,name,delegate{Click(entry);request="product1";}).At(entry).Lock(!Controls.Enabled(entry));
            }
            list.Group=L("products");
            for(int i=1;i<=4;i++) {
                var g=Get("shopItemList"+i);
                if(!On(g))continue;
                string item=Join(Label(g,"shopItemListName"),Words.Price(Label(g,"shopItemListPrice")),Stock(Child(g,"shopItemAvailability")));
                var button=Part<buyButtonInterface>(Child(g,"shopItemListBuyButton"));
                Button(list,button,"product"+i,item).More(Illustration("productArt",Child(g,"shopItemListImage")));
            }
            string reason=Label("shopNotAvailable");
            if(reason!="")list.Message=reason;
            return list;
        }
    }
}
