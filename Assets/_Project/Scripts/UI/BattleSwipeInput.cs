using UnityEngine;
using UnityEngine.EventSystems;

namespace FitQuest
{
    /// <summary>전투 영역의 손가락 위치를 영웅의 2D 추격 이동으로 전달한다.</summary>
    public sealed class BattleSwipeInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public GameView View;
        public float DashThresholdPixels = 34f;
        public float DashWindowSeconds = .55f;
        private Vector2 startPosition;
        private float startTime;
        private bool moved;

        public void OnPointerDown(PointerEventData eventData)
        {
            startPosition=eventData.position;
            startTime=Time.unscaledTime;
            moved=false;
            View?.MoveHeroToScreen(eventData.position);
        }

        public void OnBeginDrag(PointerEventData eventData)=>Move(eventData);
        public void OnDrag(PointerEventData eventData)=>Move(eventData);
        public void OnEndDrag(PointerEventData eventData)=>Finish(eventData);
        public void OnPointerUp(PointerEventData eventData)=>Finish(eventData);

        private void Move(PointerEventData eventData)
        {
            if(View==null)return;
            moved=true;
            View.MoveHeroToScreen(eventData.position);
        }

        private void Finish(PointerEventData eventData)
        {
            if(View==null||!moved||Time.unscaledTime-startTime>DashWindowSeconds)return;
            Vector2 flick=eventData.position-startPosition;
            if(flick.magnitude>=DashThresholdPixels)View.DashHero(flick);
        }
    }
}
