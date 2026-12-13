using KagerouPrototype;
using LBoL.Core.Battle;
using LBoL.Core.Cards;
using LBoL.Presentation.Units;
using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Panels;
using UnityEngine;
using UnityEngine.UI;

namespace KagerouPrototype
{
    internal sealed class HeldWolfFlight : MonoBehaviour
    {
        internal sealed class Origin
        {
            internal Canvas canvas;
            internal CardUi cards;
            internal BattleController battle;
            internal Vector2 start;
        }
        private Origin origin;
        private Card card;
        private CardZone destination;
        private RectTransform rect;
        private Image ink;
        private float born, flightStart=-1f;
        private const float Duration=.32f;
        private static Camera CameraFor(Canvas c)=>c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera;

        internal static Origin Capture(KgHoldingBack status)
        {
            var view=GameDirector.Player;
            if(view==null||view.Unit!=status.Owner||view.StatusWidget==null)return null;
            var widget=view.StatusWidget.FindStatusEffect(status);
            var board=UiManager.GetPanel<PlayBoard>();
            if(widget==null||board==null||!board.IsVisible||board.CardUi==null)return null;
            var from=widget.GetComponentInParent<Canvas>();var to=board.GetComponentInParent<Canvas>()?.rootCanvas;
            if(from==null||to==null)return null;
            var screen=RectTransformUtility.WorldToScreenPoint(CameraFor(from.rootCanvas),widget.transform.position);
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)to.transform,screen,CameraFor(to),out var start))return null;
            return new Origin {canvas=to,cards=board.CardUi,battle=status.Battle,start=start};
        }

        internal static void Show(Origin origin,Card card)
        {
            if(origin?.canvas==null||card==null||(card.Zone!=CardZone.Hand&&card.Zone!=CardZone.Discard))return;
            var go=new GameObject("Kagerou.HeldWolf."+card.Zone,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.transform.SetParent(origin.canvas.transform,false);
            var f=go.AddComponent<HeldWolfFlight>();
            f.origin=origin;f.card=card;f.destination=card.Zone;f.born=Time.unscaledTime;
            f.rect=(RectTransform)go.transform;f.rect.sizeDelta=new Vector2(54,54);f.rect.localPosition=origin.start;
            f.ink=go.GetComponent<Image>();f.ink.sprite=ArtAssets.Icon("icon-grassroots-hold");f.ink.preserveAspect=true;f.ink.raycastTarget=false;
            go.transform.SetAsLastSibling();
        }
        private void LateUpdate()
        {
            if(origin?.canvas==null||origin.cards==null||GameDirector.Player?.Unit?.Battle!=origin.battle||card.Zone!=destination){Destroy(gameObject);return;}
            Vector3 endWorld;
            if(destination==CardZone.Discard)endWorld=origin.cards.DiscardPosition;
            else {
                var widget=origin.cards.FindHandWidget(card);
                if(widget==null){if(Time.unscaledTime-born>.4f)Destroy(gameObject);return;}
                endWorld=widget.transform.position;
            }
            var canvas=origin.canvas;var cam=CameraFor(canvas);
            var screen=RectTransformUtility.WorldToScreenPoint(cam,endWorld);
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,screen,cam,out var end)){Destroy(gameObject);return;}
            if(flightStart<0f)flightStart=Time.unscaledTime;
            float t=Mathf.Clamp01((Time.unscaledTime-flightStart)/Duration);
            rect.localPosition=Vector2.Lerp(origin.start,end,t)+Vector2.up*(Mathf.Sin(Mathf.PI*t)*42f);
            rect.localScale=Vector3.one*Mathf.Lerp(1f,.65f,t);
            ink.color=new Color(1f,1f,1f,Mathf.Min(1f,(1f-t)*5f));
            if(t>=1f)Destroy(gameObject);
        }
    }
}
