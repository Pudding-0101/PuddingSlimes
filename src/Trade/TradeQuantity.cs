using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.TradeTerms;

namespace Pudding.Slimes
{
    public sealed partial class TradeScreen
    {
        RectTransform quantityRow;
        KInputTextField lotInput;
        Choice minus,plus,maximum;
        bool editingLots;
        int beforeEdit;

        void BuildQuantity()
        {
            quantityRow=Box(options,1,-1,31,28);
            var caption=Label(quantityRow,1,67,0,28,14);
            caption.text=Pick("购买份数","Quantity");
            caption.rectTransform.anchorMax=new Vector2(0,1);
            caption.rectTransform.offsetMax=new Vector2(67,0);
            minus=MakeButton(Box(quantityRow,68,97,0,28,0,0),()=>AdjustLots(-1));
            plus=MakeButton(Box(quantityRow,-92,-63,0,28,1,1),()=>AdjustLots(1));
            maximum=MakeButton(Box(quantityRow,-59,0,0,28,1,1),()=>AdjustLots(0));

            // Configure the viewport before TMP enables the field. During editing
            // the player's text belongs to the input, never the periodic redraw.
            var box=Box(quantityRow,99,-94,0,28);
            box.gameObject.SetActive(false);
            var bg=box.gameObject.AddComponent<Image>();
            var view=Box(box,3,-3,0,28);
            view.gameObject.AddComponent<RectMask2D>();
            var text=Label(view,0,0,0,28,15,true);
            text.color=Inky;
            text.richText=false;
            text.enableAutoSizing=false;
            text.fontSize=15;
            text.overflowMode=TextOverflowModes.Overflow;
            lotInput=box.gameObject.AddComponent<KInputTextField>();
            lotInput.targetGraphic=bg;
            lotInput.textViewport=view;
            lotInput.textComponent=text;
            lotInput.richText=false;
            lotInput.lineType=TMP_InputField.LineType.SingleLine;
            lotInput.onFocusSelectAll=true;
            lotInput.restoreOriginalTextOnEscape=true;
            lotInput.customCaretColor=true;
            lotInput.caretColor=Inky;
            lotInput.selectionColor=new Color32(41,140,143,100);
            lotInput.navigation=new Navigation{mode=Navigation.Mode.None};
            var colors=lotInput.colors;
            colors.normalColor=new Color32(229,241,246,255);
            colors.selectedColor=Mint;
            lotInput.colors=colors;
            lotInput.onFocus+=()=>{
                if(editingLots)return;
                beforeEdit=quantity;
                editingLots=true;
                if(DetailsScreen.Instance!=null)DetailsScreen.Instance.SetIsEditing(true);
            };
            lotInput.onValueChanged.AddListener(value=>{
                if(target==null || tab!=Buy)return;
                // Reject the whole string rather than buying 15 lots for a pasted "1.5".
                quantity=ReadLots(value);
                Draw();
            });
            lotInput.onEndEdit.AddListener(value=>{
                if(!editingLots)return;
                ReleaseKeyboard();
                if(lotInput.wasCanceled)SetQuantity(beforeEdit);
                else SetQuantity(ReadLots(value));
                Draw();
            });
            box.gameObject.SetActive(true);
        }
        void ReleaseKeyboard()
        {
            if(!editingLots)return;
            editingLots=false;
            if(DetailsScreen.Instance!=null && KScreenManager.Instance!=null)
                DetailsScreen.Instance.SetIsEditing(false);
        }
        void EndQuantityEdit()
        {
            ReleaseKeyboard();
            if(lotInput!=null && lotInput.isFocused)lotInput.DeactivateInputField();
        }
        void SetQuantity(int value)
        {
            quantity=value;
            lotInput.SetTextWithoutNotify(value>0?value.ToString():"");
        }
        void AdjustLots(int delta)
        {
            if(target==null || tab!=Buy || !isActiveAndEnabled)return;
            var account=target.Account;
            if(account==null)return;
            int key=Key(selected);
            EndQuantityEdit();
            if(delta==0){
                int count=ShopMax(account.Points,key,TradeStation.Researched);
                if(count>0)SetQuantity(count);
            }else if(delta<0 && quantity>1)SetQuantity(quantity-1);
            else if(delta>0 && quantity<LotLimit(key))SetQuantity(quantity+1);
            Draw();
        }
        string QuantityHint(int credits,int key)
        {
            var good=Purchase(key);
            int limit=LotLimit(key),affordable=ShopMax(credits,key,TradeStation.Researched);
            minus.Show("−",false,quantity>1);
            plus.Show("+",false,quantity<limit);
            maximum.Show(Pick("最大","Max"),true,affordable>0);
            if(quantity>limit)return Pick($"单笔最多 {limit:N0} 份，请分批购买。",$"Up to {limit:N0} lots per order. Split larger orders.");
            string name=MaterialName(good);
            return Pick($"{name}每份 {good.Kg} kg · {good.Cost} 点　可购 {affordable:N0} 份",
                $"{name} · {good.Kg} kg for {good.Cost} credits · Max {affordable:N0}");
        }
    }
}
