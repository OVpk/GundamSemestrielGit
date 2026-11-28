using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class MechaFocusInputZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private float clickMaxDistance = 25f;
    [SerializeField] private float swipeMinDistance = 60f;

    public event Action OnClick;
    public event Action OnSwipeLeft;
    public event Action OnSwipeRight;

    private Vector2 pointerDownPos;
    private bool isPointerDown;

    private void OnDisable()
    {
        isPointerDown = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerDownPos = eventData.position;
        isPointerDown = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPointerDown) return;
        isPointerDown = false;

        Vector2 delta = eventData.position - pointerDownPos;

        if (delta.magnitude <= clickMaxDistance)
        {
            OnClick?.Invoke();
            return;
        }

        if (Mathf.Abs(delta.x) >= swipeMinDistance && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            if (delta.x < 0f)
                OnSwipeLeft?.Invoke();
            else
                OnSwipeRight?.Invoke();
        }
    }
}