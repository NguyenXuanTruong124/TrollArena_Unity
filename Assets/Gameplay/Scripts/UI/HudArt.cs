using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Capstone.Gameplay.UI
{
    // Native pixels match CanvasScaler reference pixels (1920 x 1080, PPU 100).
    public static class HudArt
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        public static Sprite Get(string name)
        {
            if (!Sprites.TryGetValue(name, out var s) || s == null)
                Sprites[name] = s = Resources.Load<Sprite>("HudArtV1/" + name);
            return s;
        }
        public static bool Set(Image image, string name)
        {
            var s = Get(name); if (s == null || image == null) return false;
            image.sprite = s; image.color = Color.white; image.type = Image.Type.Simple;
            image.rectTransform.localScale = Vector3.one;
            image.SetNativeSize(); image.raycastTarget = false; return true;
        }
        public static Sprite ItemIcon(string displayName)
        {
            var key=(displayName ?? "").ToLowerInvariant();
            if(key.Contains("notebook"))return Get("NotebookPackage");
            if(key.Contains("education"))return Get("EducationBook");
            if(key.Contains("clothes"))return Get("WinterClothesBox");
            if(key.Contains("mystery"))return Get("MysteryBox");
            return null;
        }
        private static void Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = parent.Find(name) as RectTransform; if (rt == null) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0,1); rt.pivot = new Vector2(0,1);
            rt.anchoredPosition = new Vector2(x,-y); rt.sizeDelta = new Vector2(w,h);
        }
        private static void Hide(Transform p, string n) { var t = p.Find(n); if (t != null) t.gameObject.SetActive(false); }
        public static void Apply(RectTransform root)
        {
            var timer=root.Find("Timer");
            if(Set(timer.GetComponent<Image>(),"Timer"))
            {
                Hide(timer,"SnowCap"); Hide(timer,"ClockIcon"); Box(timer,"TimerText",96,26,182,60);
                timer.Find("TimerText").GetComponent<Text>().fontSize=42;
            }
            var item=root.Find("ItemSlot");
            if(Set(item.GetComponent<Image>(),"ItemSlot"))
            {
                Hide(item,"SnowCap"); Box(item,"ItemIcon",43,32,76,76); Box(item,"ItemLabel",18,62,126,30);
                var empty=item.Find("ItemLabel").GetComponent<Text>(); empty.fontSize=24;
                empty.alignment=TextAnchor.MiddleCenter; empty.color=HudTheme.Ivory;
                ((RectTransform)item).anchoredPosition=new Vector2(28,-28);
            }
            var stamina=root.Find("Stamina");
            if(Set(stamina.GetComponent<Image>(),"StaminaFrame"))
            {
                ((RectTransform)stamina).anchoredPosition=new Vector2(28,-320);
                var backing=new GameObject("HeaderBacking",typeof(Image)).GetComponent<Image>();
                backing.transform.SetParent(stamina,false); backing.sprite=HudTheme.Panel;
                backing.type=Image.Type.Sliced; backing.color=new Color(.16f,.10f,.075f,.90f);
                backing.raycastTarget=false; Box(stamina,"HeaderBacking",0,-30,352.8f,30);
                var title=new GameObject("StaminaLabel",typeof(Text)).GetComponent<Text>();
                title.transform.SetParent(stamina,false); title.font=HudTheme.Font; title.fontSize=23;
                title.fontStyle=FontStyle.Bold; title.color=HudTheme.Ivory; title.text="STAMINA";
                title.raycastTarget=false; Box(stamina,"StaminaLabel",4,-28,210,28);
                Hide(stamina,"StaminaIcon"); var track=stamina.Find("Track");
                track.GetComponent<Image>().enabled=false; Box(stamina,"Track",36,20,297,18);
                var fill=track.Find("Fill").GetComponent<Image>();
                if(Set(fill,"StaminaFill"))
                {
                    Box(track,"Fill",0,0,297,18); fill.type=Image.Type.Filled;
                    fill.fillMethod=Image.FillMethod.Horizontal; fill.fillOrigin=0;
                }
            }
            var board=root.Find("Scoreboard");
            if(Get("Row0")!=null)
            {
                board.GetComponent<Image>().enabled=false; Hide(board,"SnowCap");
                ((RectTransform)board).sizeDelta=new Vector2(386,414);
                for(int i=0;i<4;i++)
                {
                    var row=board.Find("Row"+i); Set(row.GetComponent<Image>(),"Row"+i);
                    ((RectTransform)row).anchoredPosition=new Vector2(8,-i*102);
                    Box(row,"Rank",24,35,34,34);
                    Box(row,"Name",144,31,145,43); Box(row,"Score",302,31,53,43);
                    var rank=row.Find("Rank").GetComponent<Text>(); rank.alignment=TextAnchor.MiddleCenter; rank.fontStyle=FontStyle.Bold; rank.fontSize=28; rank.color=Color.white;
                    var score=row.Find("Score").GetComponent<Text>(); score.alignment=TextAnchor.MiddleCenter; score.fontSize=30; score.resizeTextForBestFit=true; score.resizeTextMinSize=20; score.resizeTextMaxSize=30;
                    var name=row.Find("Name").GetComponent<Text>(); name.resizeTextForBestFit=true; name.fontStyle=FontStyle.Bold; name.resizeTextMinSize=20; name.resizeTextMaxSize=28; name.horizontalOverflow=HorizontalWrapMode.Wrap; name.verticalOverflow=VerticalWrapMode.Truncate;
                    var avatar=Get("Avatar"); if(avatar!=null)
                    {
                        var chip=row.Find("Chip").GetComponent<Image>(); chip.sprite=HudTheme.Circle; Box(row,"Chip",72,20,62,62);
                        var mask=chip.gameObject.AddComponent<Mask>(); mask.showMaskGraphic=false;
                        var portrait=new GameObject("Portrait",typeof(Image)).GetComponent<Image>();
                        portrait.transform.SetParent(chip.transform,false); Set(portrait,"Avatar");
                    }
                }
            }
            foreach(var t in root.GetComponentsInChildren<Text>())
            {
                var outline=t.GetComponent<Shadow>(); if(outline==null) outline=t.gameObject.AddComponent<Shadow>();
                outline.effectColor=new Color(0.12f,0.07f,0.03f,0.8f); outline.effectDistance=new Vector2(1.5f,-1.5f);
            }
        }
        public static void ApplyTag(RectTransform root, Image plate, int index)
        {
            if(!Set(plate,"Tag"+Mathf.Clamp(index,0,3)))return;
            root.sizeDelta=new Vector2(180,64);
            var rt=plate.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.pivot=new Vector2(.5f,.5f);rt.anchoredPosition=Vector2.zero;
            Hide(rt,"ColorBar");Hide(root,"Pointer");
            var name=rt.Find("Name").GetComponent<Text>();Box(rt,"Name",36,11,108,30);
            name.fontSize=20;name.resizeTextForBestFit=true;name.resizeTextMinSize=12;name.resizeTextMaxSize=20;
        }
    }
}
