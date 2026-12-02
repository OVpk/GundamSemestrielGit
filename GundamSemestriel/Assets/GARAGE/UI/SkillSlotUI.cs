using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SkillSlotUI : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IInitializePotentialDragHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("Visuel")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite emptySlotSprite;
    [SerializeField] private GameObject selectionHighlight;
    [Range(0.1f, 1f)]
    [SerializeField] private float alphaWhileDragging = 0.4f;

    public SkillData Skill { get; private set; }
    public bool IsEquippedSlot { get; private set; }
    public int EquippedSlotIndex { get; private set; } = -1;
    public RectTransform RectTransform => (RectTransform)transform;

    private SkillEquipMenuUI menuUI;
    private ScrollRect parentScrollRect;

    private bool isPointerDown;
    private bool isDetachedDragging;
    private bool isScrollingParent;
    private bool hasMovedBeyondThreshold;
    private float pointerDownTime;
    private Vector2 pointerDownPos;
    private Vector2 currentPointerPos;

    public void Setup(SkillEquipMenuUI menu, SkillData skill, bool isEquippedSlot, int equippedSlotIndex = -1, ScrollRect scrollRect = null)
    {
        menuUI = menu;
        IsEquippedSlot = isEquippedSlot;
        EquippedSlotIndex = equippedSlotIndex;
        parentScrollRect = scrollRect;

        SetSkill(skill);
        SetSelected(false);
    }

    public void SetSkill(SkillData skill)
    {
        Skill = skill;
        UpdateVisual();
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
            selectionHighlight.SetActive(selected && Skill != null);
    }

    private void UpdateVisual()
    {
        if (iconImage == null) return;

        if (Skill != null && Skill.Icon != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = Skill.Icon;
            SetIconAlpha(1f);
        }
        else if (emptySlotSprite != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = emptySlotSprite;
            SetIconAlpha(1f);
        }
        else
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
        }
    }

    private void SetIconAlpha(float alpha)
    {
        if (iconImage == null) return;
        Color c = iconImage.color;
        c.a = alpha;
        iconImage.color = c;
    }

    private void Update()
    {
        if (!isPointerDown || isDetachedDragging || isScrollingParent || hasMovedBeyondThreshold)
            return;

        if (menuUI == null || Skill == null)
            return;

        if (Time.unscaledTime - pointerDownTime >= menuUI.HoldDuration)
        {
            isDetachedDragging = true;
            SetIconAlpha(alphaWhileDragging);
            menuUI.BeginSkillDrag(this, currentPointerPos);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Skill == null || menuUI == null) return;

        isPointerDown = true;
        isDetachedDragging = false;
        isScrollingParent = false;
        hasMovedBeyondThreshold = false;
        pointerDownTime = Time.unscaledTime;
        pointerDownPos = eventData.position;
        currentPointerPos = eventData.position;
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        if (parentScrollRect != null)
        {
            ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.initializePotentialDrag);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Le passage en scroll parent se fait dans OnDrag une fois le seuil dépassé,
        // afin d'éviter qu'un léger tremblement du doigt n'annule l'appui long.
    }

    public void OnDrag(PointerEventData eventData)
    {
        currentPointerPos = eventData.position;

        if (isDetachedDragging)
        {
            menuUI?.UpdateSkillDrag(eventData.position);
            return;
        }

        if (isScrollingParent)
        {
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
            return;
        }

        if (isPointerDown && menuUI != null)
        {
            float distance = Vector2.Distance(eventData.position, pointerDownPos);
            if (distance > menuUI.DragCancelThreshold)
            {
                hasMovedBeyondThreshold = true;

                if (parentScrollRect != null)
                {
                    isScrollingParent = true;
                    ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
                    ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
                }
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isScrollingParent)
        {
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);

            isScrollingParent = false;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPointerDown) return;

        isPointerDown = false;

        if (isDetachedDragging)
        {
            isDetachedDragging = false;
            SetIconAlpha(1f);
            menuUI?.EndSkillDrag(this, eventData.position);
        }
        else if (!isScrollingParent && !hasMovedBeyondThreshold)
        {
            menuUI?.OnSkillClicked(this);
        }
    }

    private void OnDisable()
    {
        if (isDetachedDragging)
        {
            isDetachedDragging = false;
            SetIconAlpha(1f);
            menuUI?.CancelSkillDrag();
        }

        isPointerDown = false;
        isScrollingParent = false;
        hasMovedBeyondThreshold = false;
    }
}