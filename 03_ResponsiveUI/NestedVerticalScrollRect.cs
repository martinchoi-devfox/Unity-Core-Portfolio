// Portfolio adaptation: NestedVerticalScrollRect.cs (runtime portion only).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Portfolio.UI
{
    /// <summary>Route a horizontal gesture to the parent, vertical gestures to this view.</summary>
    public sealed class NestedVerticalScrollRect : ScrollRect
    {
        [SerializeField] private ScrollRect parentScrollRect;
        private bool routeToParent;

        protected override void Awake()
        {
            base.Awake();
            if (parentScrollRect == null && transform.parent != null)
                parentScrollRect = transform.parent.GetComponentInParent<ScrollRect>();
        }

        public override void OnInitializePotentialDrag(PointerEventData e)
        {
            base.OnInitializePotentialDrag(e);
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, e,
                    ExecuteEvents.initializePotentialDrag);
        }

        public override void OnBeginDrag(PointerEventData e)
        {
            if (!IsActive()) return;
            routeToParent = parentScrollRect != null && parentScrollRect.isActiveAndEnabled &&
                            Mathf.Abs(e.delta.x) >= Mathf.Abs(e.delta.y);
            if (routeToParent)
                ExecuteEvents.Execute(parentScrollRect.gameObject, e, ExecuteEvents.beginDragHandler);
            else
                base.OnBeginDrag(e);
        }

        public override void OnDrag(PointerEventData e)
        {
            if (!IsActive()) return;
            if (!routeToParent) base.OnDrag(e);
            else if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, e, ExecuteEvents.dragHandler);
        }

        public override void OnEndDrag(PointerEventData e)
        {
            if (!routeToParent) base.OnEndDrag(e);
            else if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, e, ExecuteEvents.endDragHandler);
            routeToParent = false;
        }
    }
}
