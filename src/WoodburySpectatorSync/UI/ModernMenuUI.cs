using System;
using UnityEngine;
using UnityEngine.UI;

namespace WoodburySpectatorSync.UI
{
    internal static class ModernMenuUI
    {
        public static readonly Color Accent=new Color(.94f,.43f,.32f);
        public static readonly Color Ink=new Color(.025f,.03f,.036f);
        public static readonly Color Card=new Color(.046f,.059f,.068f,.965f);
        public static readonly Color Muted=new Color(.68f,.71f,.72f);
        public static readonly Color ButtonFill=new Color(.117f,.139f,.155f);
        public static readonly Color Paper=new Color(.94f,.925f,.89f);
        public static readonly Color Divider=new Color(.23f,.25f,.26f,.64f);
        private static Font _font;
        public static Font Font => _font!=null?_font:(_font=UnityEngine.Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},32));
        public static RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
        {
            var obj=new GameObject(name,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            var r=(RectTransform)obj.transform; r.anchorMin=new Vector2(x,y); r.anchorMax=new Vector2(x+width,y+height); r.offsetMin=r.offsetMax=Vector2.zero; return r;
        }
        public static RectTransform Panel(Transform parent,string name,float x,float y,float width,float height,Color color)
        { var r=Rect(parent,name,x,y,width,height); var image=r.gameObject.AddComponent<Image>(); image.color=color; return r; }
        public static Text Text(Transform parent,string value,float x,float y,float w,float h,int size=24,Color? color=null)
        {
            var r=Rect(parent,value,x,y,w,h); var text=r.gameObject.AddComponent<Text>(); text.font=Font; text.text=value;
            text.supportRichText=false; text.color=color??Paper; text.fontSize=size; text.resizeTextForBestFit=true;
            text.resizeTextMinSize=Math.Max(12,(int)(size*.7f)); text.resizeTextMaxSize=size; text.alignment=TextAnchor.MiddleLeft;
            text.horizontalOverflow=HorizontalWrapMode.Wrap; text.verticalOverflow=VerticalWrapMode.Truncate; text.raycastTarget=false; return text;
        }
        public static Button Button(Transform parent,string label,float x,float y,float w,float h,Action click,bool primary=false)
        {
            var r=Panel(parent,label,x,y,w,h,primary?Accent:ButtonFill);
            var text=Text(r,label,.07f,.02f,.86f,.96f,20,primary?Ink:(Color?)null); text.alignment=TextAnchor.MiddleCenter;
            var button=r.gameObject.AddComponent<Button>(); button.targetGraphic=r.GetComponent<Image>();
            var colors=button.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1.2f,1.2f,1.2f); colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.8f,.8f,.8f); colors.disabledColor=new Color(.48f,.48f,.48f,.90f); colors.fadeDuration=.10f; button.colors=colors;
            text.fontStyle=FontStyle.Bold;
            button.navigation=new Navigation{mode=Navigation.Mode.Automatic}; button.onClick.AddListener(()=>click()); return button;
        }
        public static InputField Field(Transform parent,string label,float x,float y,float w,string value,int limit)
        {
            var row=Rect(parent,label,x,y,w,.17f); Text(row,label,0,.65f,1,.34f,17,Muted);
            var box=Panel(row,"Input",0,0,1,.585f,Ink);
            Panel(box,"Baseline",0,0,1,.034f,Divider).GetComponent<Image>().raycastTarget=false;
            var text=Text(box,"",.035f,.05f,.93f,.9f,21);
            text.resizeTextForBestFit=false; text.horizontalOverflow=HorizontalWrapMode.Overflow;
            var input=box.gameObject.AddComponent<InputField>(); input.textComponent=text; input.targetGraphic=box.GetComponent<Image>();
            input.characterLimit=limit; input.lineType=InputField.LineType.SingleLine; input.text=value;
            var colors=input.colors; colors.selectedColor=new Color(2.2f,2.2f,2.2f); input.colors=colors;
            input.customCaretColor=true; input.caretColor=Accent;
            input.selectionColor=new Color(.85f,.28f,.22f,.45f); return input;
        }
    }
}
