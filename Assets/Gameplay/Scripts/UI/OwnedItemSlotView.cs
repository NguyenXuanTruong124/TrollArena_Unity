using UnityEngine;
using UnityEngine.UI;

namespace Capstone.Gameplay.UI
{
    public enum OwnedItemKind { None, FreezeTrap, SnowballLauncher }

    /// <summary>Presentation of authoritative inventory state; never rolls random rewards.</summary>
    [DisallowMultipleComponent]
    public sealed class OwnedItemSlotView : MonoBehaviour
    {
        private Image icon;
        private Text label;
        public OwnedItemKind Item { get; private set; }
        public bool IsResolving { get; private set; }
        public bool IsPreview { get; private set; }

        private void Awake()
        {
            icon=transform.Find("ItemIcon").GetComponent<Image>();
            label=transform.Find("ItemLabel").GetComponent<Text>();
            icon.type=Image.Type.Simple; icon.preserveAspect=true;
            var rt=icon.rectTransform;
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
            rt.anchoredPosition=new Vector2(0,-8); rt.localScale=Vector3.one;
            var backing=new GameObject("ItemNameBacking",typeof(Image)).GetComponent<Image>();
            backing.transform.SetParent(transform,false); backing.sprite=HudTheme.Panel;
            backing.type=Image.Type.Sliced; backing.color=new Color(.16f,.10f,.075f,.9f); backing.raycastTarget=false;
            var br=backing.rectTransform;br.anchorMin=br.anchorMax=br.pivot=new Vector2(0,1);
            br.anchoredPosition=new Vector2(0,-138);br.sizeDelta=new Vector2(162.4f,28);
            label.transform.SetAsLastSibling();
            var lr=label.rectTransform;lr.anchorMin=lr.anchorMax=lr.pivot=new Vector2(0,1);
            lr.anchoredPosition=new Vector2(4,-138);lr.sizeDelta=new Vector2(154.4f,28);
            label.fontSize=22;label.fontStyle=FontStyle.Bold;label.alignment=TextAnchor.MiddleCenter;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=16;label.resizeTextMaxSize=22;
            label.color=HudTheme.Ivory;
            ClearOwnedItem();
        }

        // Call ONLY after the game's inventory has accepted the random result.
        public void SetOwnedItem(OwnedItemKind item)
        {
            IsPreview=false;IsResolving=false;Item=item;
            string spriteName;string title;
            switch(item)
            {
                case OwnedItemKind.FreezeTrap: spriteName="FreezeTrapIcon";title="BẪY BĂNG";break;
                case OwnedItemKind.SnowballLauncher: spriteName="SnowballLauncherIcon";title="SÚNG TUYẾT";break;
                default: Item=OwnedItemKind.None;spriteName="MysteryBox";title="CHƯA CÓ ĐỒ";break;
            }
            icon.sprite=HudArt.Get(spriteName);
            icon.enabled=icon.sprite!=null;
            if(icon.sprite!=null)icon.SetNativeSize();
            icon.color=Item==OwnedItemKind.None?new Color(1,1,1,.28f):Color.white;
            label.text=title;
        }

        public void ClearOwnedItem() { SetOwnedItem(OwnedItemKind.None); }

        // Preserve an existing item until the inventory explicitly replaces/clears it.
        public void ShowResolvingGift()
        {
            if(Item!=OwnedItemKind.None)return;
            IsPreview=false;IsResolving=true;
            icon.sprite=HudArt.Get("MysteryBox");icon.enabled=icon.sprite!=null;
            if(icon.sprite!=null)icon.SetNativeSize();
            icon.color=Color.white;label.text="ĐANG MỞ…";
        }

        [ContextMenu("Preview/Snowball launcher")]
        public void PreviewLauncher(){SetOwnedItem(OwnedItemKind.SnowballLauncher);IsPreview=true;}
        [ContextMenu("Preview/Freeze trap")]
        public void PreviewTrap(){SetOwnedItem(OwnedItemKind.FreezeTrap);IsPreview=true;}
        [ContextMenu("Preview/Empty")]
        public void PreviewEmpty(){ClearOwnedItem();IsPreview=true;}
    }
}
