using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    public sealed partial class GunArmyUI
    {
        private Text chestReceipt;
        private float receiptRemaining;

        public void ShowArtifactReceipt(string message)
        {
            if (!chestContent) return;
            if (!chestReceipt)
            {
                var strip = CreateImage("Artifact Receipt",chestContent,Vector2.zero,Vector2.one,
                    Vector2.zero,Vector2.zero,new Color32(43,28,48,245));
                SetCardBounds(strip,100,48,520,54);
                var image = strip.GetComponent<Image>();
                image.sprite = GunArmyVisuals.GetRoundedRectSprite();
                image.type = Image.Type.Sliced;
                image.raycastTarget = false;
                chestReceipt = CreateText("Receipt Text",strip,Vector2.zero,Vector2.one,
                    new Vector2(12,0),new Vector2(-12,0),string.Empty,26,TextAnchor.MiddleCenter,
                    FontStyle.Bold,new Color32(255,221,143,255));
            }
            chestReceipt.text = message;
            receiptRemaining = 2.4f;
            chestReceipt.transform.parent.gameObject.SetActive(!IsEquipOfferOpen);
        }

        private void UpdateArtifactReceipt()
        {
            if (!chestReceipt || receiptRemaining <= 0f) return;
            if (!game.IsChestOpen) receiptRemaining = 0f;
            else if (!IsEquipOfferOpen) receiptRemaining -= Time.unscaledDeltaTime;
            chestReceipt.transform.parent.gameObject.SetActive(!IsEquipOfferOpen && receiptRemaining > 0f);
        }

        private GunArmyFormBadge formBadge;
        private Text chestProjectionText, chestDiscountText, chestQuoteLabel;

        private static void SetCardBounds(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x / UpdatedDesignWidth, 1f - (y + height) / UpdatedDesignHeight);
            rect.anchorMax = new Vector2((x + width) / UpdatedDesignWidth, 1f - y / UpdatedDesignHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void EnsureMutationHeader()
        {
            if (formBadge) return;
            // The old fixed label is printed on the card. Sample an equal-size blank area
            // of the same parchment, leaving the source sprite and its borders untouched.
            var paper = CreateRect("Chest label paper", chestContent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            SetCardBounds(paper.rectTransform,160,324,100,42);
            paper.texture = chestCardFrame.sprite.texture;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(chestCardFrame.sprite);
            paper.uvRect = new Rect(uv.x + 400f/660f*(uv.z-uv.x), uv.y + 479f/745f*(uv.w-uv.y),
                100f/660f*(uv.z-uv.x),42f/745f*(uv.w-uv.y));
            paper.raycastTarget = false;
            var rim = CreateRect("Chest badge",chestContent,Vector2.zero,Vector2.one,
                Vector2.zero,Vector2.zero);
            formBadge = rim.gameObject.AddComponent<GunArmyFormBadge>();
            formBadge.raycastTarget = false;
            if (!chestQualityText)
                chestQualityText = CreateUpdatedText("Chest Quality",chestContent,0,0,96,38,
                    string.Empty,24,TextAnchor.MiddleCenter,Color.white);
            chestQualityText.transform.SetParent(rim,false);
            chestQualityText.rectTransform.anchorMin = Vector2.zero;
            chestQualityText.rectTransform.anchorMax = Vector2.one;
            chestQualityText.rectTransform.offsetMin = chestQualityText.rectTransform.offsetMax = Vector2.zero;
            chestQualityText.alignByGeometry = chestNameText.alignByGeometry = true;
            chestQualityText.fontStyle = chestNameText.fontStyle = FontStyle.Bold;
            chestQualityText.resizeTextMinSize = 12;
            chestQualityText.resizeTextMaxSize = chestQualityText.fontSize = 24;
            chestNameText.resizeTextMaxSize = chestNameText.fontSize = 34;
            if (chestNameText.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            if (chestOfferIcon) // Existing card after a live script reload.
            {
                foreach (var icon in new[]{chestOfferIcon,chestSilhouetteIcon})
                    SetCardBounds(icon.rectTransform,103.8f,369.66f,512.4f,236.68f);
            }
        }

        private void SetOfferTitle(string name, WeaponQuality? quality)
        {
            bool mutated = quality.HasValue && quality.Value != WeaponQuality.Normal;
            var badge = formBadge.rectTransform;
            badge.gameObject.SetActive(quality.HasValue);
            formBadge.color = mutated ? new Color32(22,61,71,255) : new Color32(96,67,80,255);
            chestQualityText.text = mutated ? "变异" : "普通";
            chestQualityText.color = mutated ? new Color32(255,211,124,255) : Color.white;
            chestNameText.text = name;
            chestNameText.color = new Color32(60,32,32,255);
            float width = Mathf.Min(300f, chestNameText.preferredWidth + 10f);
            float left = (UpdatedDesignWidth - width - (quality.HasValue ? 114f : 0f)) / 2f;
            SetCardBounds(badge,left,325,96,38);
            SetCardBounds(chestNameText.rectTransform,left + (quality.HasValue ? 114f : 0f),321,width,46);
        }

        private void EnsureChestHints()
        {
            EnsureMutationHeader();
            if (chestProjectionText) return;
            Text Row(string name,float y,float h,int size) => CreateUpdatedText(name,chestContent,
                84,y,552,h,string.Empty,size,TextAnchor.MiddleCenter,ChestInkColor);
            if (!chestBenefitText) chestBenefitText = Row("Chest Form",591,51,36);
            if (!chestNoteText) chestNoteText = Row("Chest Purchase Note",648,41,25);
            SetCardBounds(chestBenefitText.rectTransform,84,591,552,51);
            SetCardBounds(chestNoteText.rectTransform,84,648,552,41);
            chestBenefitText.fontSize = chestBenefitText.resizeTextMaxSize = 36;
            chestNoteText.fontSize = chestNoteText.resizeTextMaxSize = 25;
            chestBenefitText.supportRichText = true;
            chestProjectionText = Row("Chest After Purchase",749,39,23);
            chestDiscountText = Row("Chest Starter Price",228,35,22);
            chestDiscountText.color = new Color32(135,49,19,255);
            chestQuoteLabel = CreateUpdatedText("Chest Quote Label",chestContent,158,703,58,38,
                "报价",27,TextAnchor.MiddleRight,ChestInkColor);
        }

        // Dark inks remain legible on the bright card, unlike the glowing effect colors.
        private static readonly string[] FormInks =
            { "59424B","924B06","065B72","563C99","992554","AC410B","156140" };
        private static string FormLabel(WeaponQuality q) =>
            $"<color=#{FormInks[(int)q]}>{GunArmyProgression.QualityName(q)}</color>";

        private void ShowMutationPreview(WeaponData weapon, WeaponQuality quality, long price,
            WeaponProgressData progress, int level)
        {
            bool change = GunArmyProgression.WillMutate(progress,quality);
            chestBenefitText.text = change
                ? $"{FormLabel(progress.Quality)}  →  {FormLabel(quality)}"
                : FormLabel(quality) + "形态";
            bool discount = GunArmyEconomy.IsStarterDiscount(weapon,quality,price);
            string note = GunArmyEconomy.OfferNote(weapon,quality,price,progress);
            chestNoteText.text = discount ? GunArmyEconomy.AcquisitionNote(weapon,quality,progress) : note;
            chestDiscountText.text = discount ? note : string.Empty;
            var result = GunArmyProgression.PreviewOffer(progress,quality,level);
            bool raised = progress.Unlocked && result.Level > progress.Level;
            chestQuoteLabel.color = new Color32(62,26,13,255);
            chestQuoteLabel.enabled = raised || result.Quality != quality;
            string growth = raised ? $"等级 {progress.Level} → {result.Level}　" : "";
            chestProjectionText.text = chestQuoteLabel.enabled
                ? $"{growth}购买后秒伤 {GunArmyProgression.FormatDps(GunArmyProgression.GetDps(weapon,result))}"
                : GunArmyEconomy.OfferBenefit(quality);
        }
    }
}
