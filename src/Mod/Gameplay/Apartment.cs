using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace DoNotFeedTheAccess {
    public sealed partial class Access {
        static string GameWord(object raw) {
            string s=raw as string;
            if(string.IsNullOrEmpty(s))return "";
            return Clean(s.IndexOf('~')<0?s:main.@object.getString(s));
        }
        static bool Knock {
            get {
                var door=Part<doorController>("door");
                return door && Controls.Field<bool>(door,"knocking");
            }
        }
        static int DoorNotes {
            get {
                var door=Part<doorController>("door");
                var list=door?Controls.Field<UnityScript.Lang.Array>(door,"noteArray"):null;
                return list==null?0:Math.Min(3,list.length);
            }
        }
        static string DoorName() {
            // The door has a visible change marker, but its note sprites are parented
            // under an inactive object until it swings open.
            int notes=DoorNotes;
            return Join(L("door"),Knock?L("knock"):"",notes>0?(notes==1?L("oneDoorNote"):L("doorNotes",notes)):"");
        }
        View SingleMessage(string id,string title,string message,Behaviour close) {
            var v=new View(id,title);
            v.Message=message;
            v.Back=delegate{Click(close);};
            v.Add("close",L("close"),v.Back).At(close).Lock(!Controls.Enabled(close)).More(message);
            return v;
        }
        View TimePassing() {
            var screen=main.@object.blackScreenInterfaceComponent;
            bool over=screen && On(screen.gameObject) && Mathf.Abs(screen.transform.position.y)<250 &&
                !string.IsNullOrEmpty(screen.getMode());
            string kind=over?Controls.Field<string>(screen,"actionType"):"";
            var previous=covered??view;
            // The empty door swings open on the way home. The game
            // disables the job board (including the result) until it shuts.
            if(previous!=null && (previous.Id=="working" || previous.Id=="shopping") &&
                Shown("openDoor") && !Shown("doorFeedback") && Portrait()=="") {
                var visitor=Part<DoorConversationController>("doorConversation");
                if(!visitor || !visitor.conversationActive)return previous;
            }
            // toWhite clears actionType while the graphic still obscures
            // controls. Keep the same view until the fade releases them.
            if(over && screen.getMode()=="white" && screen.getBgAlphaState()>.15f) {
                if(previous!=null && (previous.Id=="sleeping" || previous.Id=="knockout" ||
                   previous.Id=="working" || previous.Id=="shopping" || previous.Id=="mystery"))return previous;
            }
            var bed=Part<bedController>("bed");
            string id="";
            if(kind=="peole")id="mystery";
            else if(kind=="sick" || kind=="sleep" || (bed && bed.isSleeping))
                id=kind=="sick" || (kind!="sleep" && bed && bed.knockOut)?"knockout":"sleeping";
            else if(kind=="work" || (main.@object.worksControllerComponent && main.@object.worksControllerComponent.isWorking))id="working";
            else if(kind=="buy" || (main.@object.fridgeControllerComponent && main.@object.fridgeControllerComponent.isBuying))id="shopping";
            if(id!="") {
                string text=over?Label(screen.gameObject,"blackScreenText"):"";
                var pass=new View(id,id=="mystery"?L("transition"):text=="" || id=="knockout"?L(id):text);
                if(over && screen.getAlphaState()>.18f) {
                    if(id=="mystery") {
                        if(text.Length>0 && text.Trim('?').Length==0)pass.Message=L("mysteryMarks",text.Length);
                        var icon=screen.peole2;
                        if(icon && On(icon.gameObject) && icon.enabled && icon.color.a>.18f && icon.sprite) {
                            string key="ad.mystery."+icon.sprite.name;
                            if(Words.Has(key))pass.Description=L(key);
                        }
                    } else {
                        if(id=="knockout")pass.Message=text;
                        pass.Description=L("ad."+id);
                    }
                }
                return pass;
            }
            if(main.@object.preEnding || On("mouse"))return null;
            var lids=Part<eyelidsTired>("parpados");
            if(!lids || !lids.enabled || !Controls.Field<bool>(lids,"eyelidsActivated") ||
               !Controls.Field<bool>(lids,"withHead"))return null;
            return new View("dozing",L("dozing")){Description=L("ad.dozing")};
        }
        View Apartment() {
            if(On("fridgeOrderFoodFastfoodTutorial"))return SingleMessage("deliveryGuide",L("tutorial"),Label("fridgeOrderFoodFastfoodTutorialText"),Part<TutorialFoodClose>("fridgeOrderFoodFastfoodTutorialButton"));
            if(On("doorFeedback"))return SingleMessage("doorNote",L("door"),Label("doorFeedbackText"),Part<doorPopupButton>("doorFeedbackClose"));
            if(On("workFeedback"))return WorkResult();
            if(On("workInfo"))return Job();
            if(On("bedOptions"))return Bed();
            if(On("fridgeOrderFoodMarket"))return Groceries(false);
            if(On("fridgeOrderFoodFastfood"))return Groceries(true);
            if(On("fridgeDoorOpen")) {
                // After a delivery the game briefly opens the fridge while
                // player control is still locked. Do not offer a serving yet.
                if(Controls.Field<bool>(main.@object.fridgeControllerComponent,"waitCloseFridge"))
                    return new View("unpacking",L("unpacking")){Description=L("ad.fridge")};
                return Fridge();
            }
            var bed=Part<bedController>("bed");
            var work=Part<WorksController>("Works");
            var v=new View("room",L("room"));
            v.Help="helpRoom";
            v.Description=L("ad.room");
            v.Group=L("room");
            v.Back=delegate{Turn("left");};
            v.Add("turn",L("turnDesk"),v.Back);
            Button(v,Part<doorController>("door"),"door",DoorName());
            if(Knock || DoorNotes>0)v.Preferred="door";
            Button(v,bed,"bed",L("bed"));
            Plant(v);
            v.Group=L("kitchen");
            Button(v,Part<fridgeDoorClick>("fridgeDoorClose"),"fridge",L("fridge"));
            AddServing(v,Part<clickFood>("coffeeMaker"));
            Button(v,Part<badgeInterface>("fridgeBadgeMarket"),"market",L("market"));
            Button(v,Part<badgeInterface>("fridgeBadgeFastfood"),"fast",L("fast"));
            if(work)Jobs(v,work);
            // A new prize must not change Home, Tab into a different section.
            Shelf(v);
            return v;
        }
        static void Turn(string direction) {
            var mix=Part<mixerController>("sounds");
            if(mix)mix.move(direction);
            main.@object.moveBackground(direction);
        }
        View Bed() {
            var v=new View("bed",L("bed"));
            v.Help="helpBed";
            v.Preferred="hours";
            v.Description=L("ad.bed");
            v.Message=Label("bedPopupText");
            v.Back=delegate{Click(Part<bedControllerInterface>("bedOptionClose"));};
            var quantity=Part<bedController>("bed");
            string hours=Label("bedOptionQuantity");
            if(hours=="")hours=L("hours",quantity.selectedHours);
            v.Read("hours",hours).Value(delegate(int d){
                Click(Part<bedControllerInterface>(d<0?"bedOptionLess":"bedOptionMore"));
            }).More(L("helpBed"));
            Button(v,Part<bedControllerInterface>("bedOptionStartSleep"),"sleep",Join(L("sleep"),hours));
            v.Add("cancel",L("cancel"),v.Back);
            return v;
        }
        View Fridge() {
            var v=new View("fridge",L("fridge"));
            v.Help="helpFridge";
            v.Description=L("ad.fridge");
            v.Back=delegate{Click(Part<fridgeDoorClick>("fridgeDoorOpen"));};
            foreach(string k in new[]{"Fruit","Yogurt","Chicken","Hotdog","Chinese","Pizza"})AddServing(v,Part<clickFood>("fridgeContent"+k));
            v.Add("back",L("close"),v.Back);
            return v;
        }
        static string Nutrition(string id) {
            var fridge=Part<FridgeController>("fridge");
            if(!fridge)return "";
            // Same metadata as clickFood.showInfo. The raw development
            // descriptions have no localization section in the retail game.
            var effects=new List<string>();
            var list=fridge.getFoodEvents(id);
            for(int i=0;list!=null && i<list.length;i++) {
                var entry=list[i] as Hashtable;
                if(entry==null)continue;
                string key="food."+entry["type"];
                if(Words.Has(key))effects.Add(L(key,Words.Effect(entry["q"])));
            }
            return string.Join(Words.Language=="ch"?"，":", ",effects.ToArray());
        }
        void AddServing(View v,clickFood food) {
            if(!food || !On(food.gameObject))return;
            string id=food.type;
            string label=L("stock",L("food."+id),food.currentQ);
            v.Add(id,label,delegate{
                if(food.currentQ<=0){Say(L("unavailable"));return;}
                food.eatFood();
            }).At(food).Lock(food.currentQ<1 || !food.enabled).More(Nutrition(id),L("helpFridge"));
        }
        View Groceries(bool fast) {
            var g=Get(fast?"fridgeOrderFoodFastfood":"fridgeOrderFoodMarket");
            string id=fast?"fast":"market";
            var v=new View(id,L(id));
            v.Help="helpOrder";
            v.Preferred=fast?"pizza":"fruit";
            v.Back=delegate{ClearFoodHover(g);main.@object.hidePopUps();};
            string eta=fast?"":Part<FridgeController>("fridge").getFastBuy()?"5":"60";
            v.Message=Join(Label(g,"fridgeOrderFoodOrderPromo"),eta==""?L("deliveryTime"):L("trip",eta));
            v.Description=L("ad."+id);
            string[] items=fast?new[]{"Pizza","HotDog","Chinese"}:new[]{"Fruits","Yogurts","Chicken","Coffee"};
            bool any=false;
            foreach(string name in items) {
                string key=name.ToLowerInvariant().TrimEnd('s');
                var item=Child(g,"fridgeOrder"+name);
                if(!On(item))continue;
                var offer=Child(item,"offerContainer");
                var deal=Part<offerInterface>(offer);
                string promo=On(offer) && deal?Words.FoodOffer(deal.offerType,TextOf(offer)):"";
                string brand=Label(item,"fridgeOrderFoodOrderText");
                string title=L("food."+key);
                string q=Label(item,"fridgeOrderFoodOrderQuantity");
                string cost=Words.Price(Label(item,"fridgeOrderFoodOrderTotal"));
                int count;
                bool selected=int.TryParse(q,out count) && count>0;
                any|=selected;
                // The printed number is the unit price before promotions.
                // The game's total applies 2-for-1 and per-unit rounding.
                var price=Part<foodPriceInterface>(item);
                string readout=selected && price?L("foodSubtotal",title,q,price.getTotal()):L("selectedFood",title,q,cost);
                var plus=Part<changeQuantityButton>(Child(item,"fridgeOrderFoodOrderMore"));
                var less=Part<changeQuantityButton>(Child(item,"fridgeOrderFoodOrderLess"));
                v.Read(key,Join(readout,promo)).More(Nutrition(key),selected?L("shelfPrice",cost):"",brand,L("helpOrder"))
                    .Value(delegate(int d){
                        int next=count+d*(deal && deal.offerType=="2x1"?2:1);
                        if(next<0 || next>99){Say(L("edge"));return;}
                        Click(d<0?less:plus);
                    });
            }
            string total=Words.Price(Label(g,"fridgeOrderFoodOrderTotal"));
            var send=Part<orderButton>(Child(g,"fridgeOrderFoodOrderButton"));
            string reason=!any?L("emptyOrder"):!Controls.Enabled(send)?L("overBudget",main.money):"";
            string order=Join(L("order",total),reason);
            v.Add("order",order,delegate{ClearFoodHover(g);send.click();}).At(send).Lock(!Controls.Enabled(send)).More(v.Message,L("money",main.money));
            v.Add("cancel",L("cancel"),v.Back);
            return v;
        }
        static void ClearFoodHover(GameObject order) {
            // Disabling an order panel from the keyboard can skip Unity's
            // OnMouseExit. Its tooltip lives outside the panel hierarchy.
            if(!On(order))return;
            foreach(var info in order.GetComponentsInChildren<foodInfoInterface>()) {
                var food=Part<clickFood>(main.getObject(info.type=="Coffee"?"coffeeMaker":"fridgeContent"+info.type));
                if(food && Controls.Field<bool>(food,"showinInfo"))food.hideInfo();
            }
        }
    }
}
