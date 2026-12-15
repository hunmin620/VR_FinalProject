using UnityEngine;
using UnityEngine.UI;
using UnityEditor.Events;
using UnityEngine.Events;

namespace VRTraining.Module3.EditorTools
{
    public static partial class LabBuilder
    {
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
            return r;
        }
        static RectTransform CanvasAt(Transform parent,string name,Vector3 pos,float w,float h,float unit,bool visor=false)
        {
            var r=Rect(parent,name,0,0,w,h);
            var canvas=r.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            if (visor) canvas.worldCamera=player.eye.GetComponent<Camera>();
            canvas.sortingOrder=visor?60:1;
            r.localScale=Vector3.one*unit;
            r.localPosition=pos;
            return r;
        }
        static Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color color,bool visor=true)
        {
            var t=Rect(p,"Text "+value,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font; t.fontSize=size; t.color=color;
            t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            t.raycastTarget=false; t.text=value;
            if (visor) t.material=overlay;
            return t;
        }
        static void Sign(Transform p,Vector3 at,float w,float h,string s,int size)
        {
            float unit=Mathf.Min(.0036f,h/80);
            RectTransform r=CanvasAt(p,s,at,w/unit,h/unit,unit);
            Label(r,s,0,0,w/unit,h/unit,size,Color.white,false);
        }
        static Image Block(Transform p,string id,float x,float y,float w,float h,Color color)
        {
            Image b=Rect(p,id,x,y,w,h).gameObject.AddComponent<Image>();
            b.material=overlay; b.color=color; b.raycastTarget=false; return b;
        }
        static void Interface()
        {
            ui.mint=C("55F5CB"); ui.red=C("FF695A"); ui.amber=C("FFCD52");
            ui.ink=C("0B1D2C"); ui.steel=C("304A5C");
            Color muted=C("B7D4DE");
            Transform view=player.eye;
            var h=CanvasAt(view,"Training HUD",V(0,.343f,.83f),1030,166,.00071f,true);
            ui.hud=h;
            Block(h,"Backing",0,0,1030,166,C("0D2231F8"));
            Block(h,"Divider",-283,0,2,115,ui.steel);
            Label(h,"경 과   시 간",-398,39,218,44,24,muted);
            ui.clock=Label(h,"00:00",-398,-16,217,83,57,ui.mint);
            ui.step=Label(h,"01 / 04",-180,45,161,40,27,ui.amber);
            ui.progress=new Image[4];
            for(int i=0;i<4;i++) ui.progress[i]=Block(h,"Phase "+i,-20+144*i,45,132,9,ui.steel);
            ui.prompt=Label(h,"벽면의 메인 차단기를 내리세요",114,-2,792,64,35,Color.white);
            ui.guidance=Label(h,"가상 훈련",114,-52,790,40,23,muted);

            var r=CanvasAt(view,"Incident report",V(0,0,1.09f),1180,680,.00099f,true);
            ui.report=r;
            Block(r,"Card",0,0,1180,680,C("0A1B29FC"));
            ui.accent=Block(r,"Outcome",0,334,1180,12,ui.mint);
            Label(r,"03    /    감전 사고 초동 구조            ·            가상 훈련 결과",0,267,1120,65,30,muted);
            Block(r,"Rule",0,216,1060,2,ui.steel);
            ui.heading=Label(r,"구조 성공",-276,138,498,111,76,ui.mint);
            Label(r,"소요 시간",100,136,199,74,33,muted);
            ui.elapsed=Label(r,"00:00",363,136,310,95,66,Color.white);
            ui.reason=Label(r,"결과",0,28,1120,104,38,Color.white);
            Block(r,"Safety",0,-93,1060,111,ui.steel);
            ui.message=Label(r,"안전 안내",0,-93,1030,107,33,ui.amber);
            ui.choices=new Button[3];
            UnityAction[] actions={game.Restart,game.Next,game.Exit};
            for(int i=0;i<3;i++)
            {
                string title=new[]{"다시하기","다음 재난으로","그만하기"}[i];
                var img=Block(r,title,(i-1)*362,-242,338,106,i==0?ui.mint:ui.steel);
                var b=ui.choices[i]=img.gameObject.AddComponent<Button>();
                b.transition=Selectable.Transition.None;
                b.targetGraphic=img;
                Label(img.transform,title,0,0,334,100,39,i==0?ui.ink:Color.white);
                UnityEventTools.AddPersistentListener(b.onClick,actions[i]);
            }
            ui.dot=Block(r,"Ray cursor",0,0,16,16,ui.red).rectTransform;
            r.gameObject.SetActive(false);
            var flash=CanvasAt(view,"Feedback",V(0,0,.35f),2000,2000,.001f,true);
            flash.GetComponent<Canvas>().sortingOrder=90;
            ui.flash=Block(flash,"Pulse",0,0,2000,2000,ui.red);
            ui.flash.gameObject.SetActive(false);
        }
    }
}
