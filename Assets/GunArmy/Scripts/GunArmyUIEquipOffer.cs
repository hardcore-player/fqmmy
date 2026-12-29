using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed partial class GunArmyUI
    {
        private GameObject equipOfferPanel;
        private Text equipOldName, equipNewName, equipOldStats, equipNewStats, equipDps, equipGain;
        private Image equipOldIcon, equipNewIcon;
        private WeaponType offeredType, replacedType;
        private bool offerFreeSlot, offerWasPaused;
        private Text offerQuestion, offerTitle, offerSubtitle, offerConfirm, offerHint;
        private CanvasGroup offerChestGroup;
        private bool offerChestRaycasts;
        private float offerChestAlpha;
        public bool IsEquipOfferOpen => equipOfferPanel && equipOfferPanel.activeSelf;

        private void BuildEquipOffer()
        {
            // The backpack and its lazy detail panel need not have been opened.
            equipOfferPanel=CreateImage("Equipment replacement",deferredUiRoot,Vector2.zero,Vector2.one,
                Vector2.zero,Vector2.zero,new Color32(24,16,36,158)).gameObject;
            var area=CreateRect("Scroll area",equipOfferPanel.transform,new Vector2(.05f,.02f),
                new Vector2(.95f,.98f),Vector2.zero,Vector2.zero);
            var panel=CreateImage("Replacement scroll",area,Vector2.zero,Vector2.one,
                Vector2.zero,Vector2.zero,Color.white);
            var art=panel.GetComponent<Image>();
            art.sprite=Resources.Load<Sprite>("GunArmyArt/EquipOfferScroll");
            art.raycastTarget=false;
            panel.gameObject.AddComponent<GunArmyEquipScroll>();
            var fit=panel.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio=art.sprite.rect.width/art.sprite.rect.height;
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            Vector2 At(float x,float y) => new Vector2(x/1086f,1-y/1448f);
            var ink=new Color32(84,44,57,255);
            var brown=new Color32(117,68,57,255);
            var ivory=new Color32(255,240,211,255);
            Text Label(string name,string value,float x,float y,float w,float h,int size,Color color)
            {
                var text=CreateText(name,panel,At(x-w/2,y+h/2),At(x+w/2,y-h/2),Vector2.zero,
                    Vector2.zero,value,size,TextAnchor.MiddleCenter,FontStyle.Bold,color);
                text.horizontalOverflow=HorizontalWrapMode.Wrap;
                text.resizeTextMinSize=10;
                text.alignByGeometry=true;
                return text;
            }
            offerTitle=Label("Title","装备替换",543,224,420,58,40,ink);
            offerSubtitle=Label("Subtitle","",543,294,680,56,34,brown);
            Image Icon(float x)
            {
                var image=CreateImage("Weapon",panel,At(x-100,555),At(x+100,365),
                    Vector2.zero,Vector2.zero,Color.white).GetComponent<Image>();
                image.preserveAspect=true;
                image.raycastTarget=false;
                return image;
            }
            equipOldIcon=Icon(355);
            equipNewIcon=Icon(731);
            equipOldName=Label("Old name","",355,578,290,44,34,ink);
            equipNewName=Label("New name","",731,578,290,44,34,ink);
            equipOldStats=Label("Old quality","",355,620,300,36,25,brown);
            equipNewStats=Label("New quality","",731,620,300,36,25,brown);
            Label("Arrow","→",543,465,110,80,45,new Color32(147,83,50,255));
            Label("Current","当前装备",455,741,172,48,23,ivory);
            Label("New","新获得",629,741,152,48,23,ivory);
            Label("Dps","秒伤",380,856,270,49,29,ink);
            Label("Gain","提升",710,856,270,49,29,ink);
            equipDps=Label("Dps values","",380,907,314,56,34,ink);
            equipGain=Label("Gain values","",710,907,275,56,36,new Color32(53,98,69,255));
            offerQuestion=Label("Question","",543,998,710,56,29,ink);
            Text ActionButton(string name,string label,float x,bool accept)
            {
                var button=CreateButton(name,panel,At(x-137,1124),At(x+137,1038),label,30,Color.white);
                button.image.sprite=Resources.Load<Sprite>("GunArmyArt/EquipOfferButton");
                button.image.type=Image.Type.Simple;
                button.image.preserveAspect=true;
                button.onClick.AddListener(()=>ResolveEquipOffer(accept));
                var text=button.GetComponentInChildren<Text>(true);
                text.color=ivory;
                text.alignByGeometry=true;
                text.rectTransform.offsetMin=new Vector2(28,7);
                text.rectTransform.offsetMax=new Vector2(-28,-7);
                text.resizeTextMinSize=12;
                return text;
            }
            ActionButton("Later","暂不装备",377,false);
            offerConfirm=ActionButton("Confirm","装备替换",709,true);
            offerHint=Label("Backpack hint","",543,1229,565,56,25,brown);
            var close=CreateButton("Close",panel,At(854,236),At(969,125),"",1,Color.clear);
            SetTransparentHitArea(close);
            close.onClick.AddListener(()=>ResolveEquipOffer(false));
            SetModalActive(equipOfferPanel,false);
        }

        public void ShowEquipOffer(WeaponType incoming,WeaponType outgoing,float oldDps,float newDps)
        {
            if (newDps<=oldDps) return;
            ShowPurchaseChoice(incoming,outgoing,oldDps,newDps,false);
        }

        public void ShowFreeEquipOffer(WeaponType incoming)
        {
            var next=GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection,incoming);
            ShowPurchaseChoice(incoming,incoming,0,GunArmyProgression.GetDps(WeaponCatalog.Get(incoming),next),true);
        }

        private void ShowPurchaseChoice(WeaponType incoming,WeaponType outgoing,float oldDps,float newDps,bool free)
        {
            if (IsEquipOfferOpen) return;
            if (!equipOfferPanel) BuildEquipOffer();
            offerFreeSlot=free;
            offeredType=incoming;
            replacedType=outgoing;
            offerWasPaused=game.IsInterfacePaused;
            offerTitle.text=free?"装备法器":"装备替换";
            offerSubtitle.text=free?"有空武器槽，可直接装备":"新法器比当前装备更强";
            offerQuestion.text=free?"是否装备新获得的法器？":"是否装备并替换当前法器？";
            offerConfirm.text=free?"立即装备":"装备替换";
            offerHint.text=free?"装备后可在背包中调整":"替换后可在背包中调整";
            var old=GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection,outgoing);
            var next=GunArmyProgression.FindOrCreate(game.SaveData.WeaponCollection,incoming);
            equipOldName.text=free?"空武器槽":WeaponCatalog.Get(outgoing).DisplayName;
            equipNewName.text=WeaponCatalog.Get(incoming).DisplayName;
            equipOldStats.text=free?"":GunArmyProgression.QualityName(old.Quality)+" · Lv."+old.Level;
            equipNewStats.text=GunArmyProgression.QualityName(next.Quality)+" · Lv."+next.Level;
            equipOldIcon.enabled=!free;
            equipOldIcon.sprite=free?null:GunArmyArt.GetWeaponReference(outgoing);
            equipNewIcon.sprite=GunArmyArt.GetWeaponReference(incoming);
            string before=GunArmyProgression.FormatDps(oldDps), after=GunArmyProgression.FormatDps(newDps);
            if (before==after)
            {
                before=oldDps.ToString("G7",System.Globalization.CultureInfo.InvariantCulture);
                after=newDps.ToString("G7",System.Globalization.CultureInfo.InvariantCulture);
            }
            equipDps.text=before+" → "+after;
            float delta=newDps-oldDps;
            equipGain.text="+"+(delta<.1f?delta.ToString("G3",System.Globalization.CultureInfo.InvariantCulture):
                GunArmyProgression.FormatDps(delta));
            // The next quote is already locked. Let its reveal finish behind the scroll.
            offerChestGroup=chestPanel?chestPanel.GetComponent<CanvasGroup>():null;
            if (offerChestGroup)
            {
                offerChestAlpha=offerChestGroup.alpha;
                offerChestRaycasts=offerChestGroup.blocksRaycasts;
                offerChestGroup.alpha=0f;
                offerChestGroup.blocksRaycasts=false;
            }
            equipOfferPanel.transform.SetAsLastSibling();
            game.SetInterfacePaused(true);
            SetModalActive(equipOfferPanel,true);
        }

        private void ResolveEquipOffer(bool accept)
        {
            if (!IsEquipOfferOpen) return;
            SetModalActive(equipOfferPanel,false);
            if (offerChestGroup)
            {
                offerChestGroup.alpha=offerChestAlpha;
                offerChestGroup.blocksRaycasts=offerChestRaycasts;
                offerChestGroup=null;
            }
            game.SetInterfacePaused(offerWasPaused);
            if (accept) game.EquipPurchasedWeapon(offeredType,offerFreeSlot?(WeaponType?)null:replacedType);
        }
    }
}
