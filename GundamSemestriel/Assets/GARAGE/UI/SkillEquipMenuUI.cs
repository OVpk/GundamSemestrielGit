using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class SkillEquipMenuUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private MechaInventory inventory;
    [SerializeField] private MechaTestProto targetMecha;

    [Header("Inventaire")]
    [SerializeField] private ScrollRect inventoryScrollRect;
    [SerializeField] private RectTransform inventoryDropZone;
    [SerializeField] private GridLayoutGroup inventoryGrid;
    [SerializeField] private SkillSlotUI inventorySlotPrefab;
    [Min(1)]
    [SerializeField] private int skillsPerRow = 4;
    [SerializeField] private bool autoResizeGridCells = true;

    [Header("Slots Équipés (3)")]
    [SerializeField] private SkillSlotUI[] equippedSlots = new SkillSlotUI[MechaTestProto.MaxSkillSlots];

    [Header("Popup")]
    [SerializeField] private SkillInfoPopupUI infoPopup;
    [SerializeField] private bool hidePopupOnDragStart = true;

    [Header("Drag and Drop (Appui long)")]
    [SerializeField] private Canvas rootCanvas;
    [SerializeField] private Image dragGhostImage;
    [SerializeField] private float holdDuration = 0.3f;
    [SerializeField] private float dragCancelThreshold = 20f;
    [SerializeField] private float ghostScale = 1.1f;

    [Header("Fade")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.25f;

    public float HoldDuration => holdDuration;
    public float DragCancelThreshold => dragCancelThreshold;

    private readonly List<SkillSlotUI> spawnedInventorySlots = new List<SkillSlotUI>();
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    private SkillSlotUI selectedSlot;
    private SkillSlotUI currentDraggedSlot;
    private Camera uiCamera;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        EnsureCanvasGroup();

        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();

        if (rootCanvas != null)
            uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

        if (inventoryDropZone == null && inventoryScrollRect != null)
            inventoryDropZone = inventoryScrollRect.GetComponent<RectTransform>();

        if (dragGhostImage != null)
        {
            dragGhostImage.raycastTarget = false;
            dragGhostImage.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    private void Start()
    {
        ApplyGridLayout();
    }

    private void Update()
    {
        if (infoPopup == null || !infoPopup.IsVisible || currentDraggedSlot != null)
            return;

        if (TryGetPointerDown(out Vector2 screenPos))
        {
            if (!IsPointerOverSkillSlotWithSkill(screenPos))
            {
                ClearSelectionAndHidePopup();
            }
        }
    }

    private CanvasGroup EnsureCanvasGroup()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        return canvasGroup;
    }

    public void Show()
    {
        CanvasGroup cg = EnsureCanvasGroup();

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (!gameObject.activeSelf)
        {
            cg.alpha = 0f;
            gameObject.SetActive(true);
        }

        cg.interactable = true;
        cg.blocksRaycasts = true;

        fadeCoroutine = StartCoroutine(FadeRoutine(1f, disableOnComplete: false));
    }

    public void Hide()
    {
        CancelSkillDrag();
        ClearSelectionAndHidePopup();

        if (!gameObject.activeSelf) return;

        CanvasGroup cg = EnsureCanvasGroup();
        cg.interactable = false;
        cg.blocksRaycasts = false;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeRoutine(0f, disableOnComplete: true));
    }

    public void HideImmediate()
    {
        CancelSkillDrag();
        ClearSelectionAndHidePopup();

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        CanvasGroup cg = EnsureCanvasGroup();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        gameObject.SetActive(false);
    }

    private IEnumerator FadeRoutine(float targetAlpha, bool disableOnComplete)
    {
        CanvasGroup cg = EnsureCanvasGroup();
        float startAlpha = cg.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        cg.alpha = targetAlpha;
        fadeCoroutine = null;

        if (disableOnComplete)
            gameObject.SetActive(false);
    }

    public void SetTargetMecha(MechaTestProto mecha)
    {
        targetMecha = mecha;
        CancelSkillDrag();
        ClearSelectionAndHidePopup();
        RefreshUI();
    }

    public void RefreshUI()
    {
        RefreshEquippedSlots();
        RefreshInventorySlots();
    }

    private void RefreshEquippedSlots()
    {
        if (equippedSlots == null) return;

        for (int i = 0; i < equippedSlots.Length; i++)
        {
            if (equippedSlots[i] == null) continue;

            SkillData equipped = targetMecha != null ? targetMecha.GetEquippedSkill(i) : null;
            equippedSlots[i].Setup(this, equipped, true, i, null);
        }
    }

    private void RefreshInventorySlots()
    {
        for (int i = 0; i < spawnedInventorySlots.Count; i++)
        {
            if (spawnedInventorySlots[i] != null)
                Destroy(spawnedInventorySlots[i].gameObject);
        }
        spawnedInventorySlots.Clear();

        ApplyGridLayout();

        if (inventory == null || inventoryGrid == null || inventorySlotPrefab == null)
            return;

        List<SkillData> availableSkills = inventory.GetAvailableSkills(targetMecha);

        foreach (SkillData skill in availableSkills)
        {
            SkillSlotUI slot = Instantiate(inventorySlotPrefab, inventoryGrid.transform);
            slot.Setup(this, skill, false, -1, inventoryScrollRect);
            spawnedInventorySlots.Add(slot);
        }
    }

    private void ApplyGridLayout()
    {
        if (inventoryGrid == null) return;

        int columns = Mathf.Max(1, skillsPerRow);
        inventoryGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        inventoryGrid.constraintCount = columns;

        if (!autoResizeGridCells) return;

        RectTransform containerRect = inventoryScrollRect != null && inventoryScrollRect.viewport != null
            ? inventoryScrollRect.viewport
            : (RectTransform)inventoryGrid.transform;

        float totalWidth = containerRect.rect.width;
        if (totalWidth <= 0f) return;

        float availableWidth = totalWidth
            - inventoryGrid.padding.left
            - inventoryGrid.padding.right
            - inventoryGrid.spacing.x * (columns - 1);

        float cellSide = Mathf.Max(10f, availableWidth / columns);
        inventoryGrid.cellSize = new Vector2(cellSide, cellSide);
    }

    public void OnSkillClicked(SkillSlotUI slot)
    {
        if (slot == null || slot.Skill == null)
        {
            ClearSelectionAndHidePopup();
            return;
        }

        if (selectedSlot != null && selectedSlot != slot)
            selectedSlot.SetSelected(false);

        selectedSlot = slot;
        selectedSlot.SetSelected(true);

        if (infoPopup != null)
            infoPopup.Show(slot.Skill);
    }

    public void BeginSkillDrag(SkillSlotUI sourceSlot, Vector2 screenPosition)
    {
        if (sourceSlot == null || sourceSlot.Skill == null) return;

        currentDraggedSlot = sourceSlot;

        if (hidePopupOnDragStart)
            ClearSelectionAndHidePopup();

        if (dragGhostImage != null)
        {
            dragGhostImage.sprite = sourceSlot.Skill.Icon;
            dragGhostImage.enabled = sourceSlot.Skill.Icon != null;
            dragGhostImage.rectTransform.sizeDelta = sourceSlot.RectTransform.rect.size;
            dragGhostImage.rectTransform.localScale = Vector3.one * ghostScale;
            dragGhostImage.transform.SetAsLastSibling();
            dragGhostImage.gameObject.SetActive(true);
            UpdateGhostPosition(screenPosition);
        }
    }

    public void UpdateSkillDrag(Vector2 screenPosition)
    {
        if (currentDraggedSlot == null) return;
        UpdateGhostPosition(screenPosition);
    }

    public void EndSkillDrag(SkillSlotUI sourceSlot, Vector2 screenPosition)
    {
        if (currentDraggedSlot != sourceSlot)
        {
            CancelSkillDrag();
            return;
        }

        HideGhost();
        currentDraggedSlot = null;

        if (targetMecha == null || sourceSlot == null || sourceSlot.Skill == null)
            return;

        if (!sourceSlot.IsEquippedSlot)
        {
            int targetSlotIndex = GetEquippedSlotIndexAtPosition(screenPosition);
            if (targetSlotIndex >= 0)
            {
                targetMecha.EquipSkill(targetSlotIndex, sourceSlot.Skill);
                ClearSelectionAndHidePopup();
                RefreshUI();
            }
        }
        else
        {
            int targetSlotIndex = GetEquippedSlotIndexAtPosition(screenPosition);
            if (targetSlotIndex >= 0)
            {
                if (targetSlotIndex != sourceSlot.EquippedSlotIndex)
                {
                    targetMecha.SwapSkills(sourceSlot.EquippedSlotIndex, targetSlotIndex);
                    ClearSelectionAndHidePopup();
                    RefreshUI();
                }
                return;
            }

            if (inventoryDropZone != null &&
                RectTransformUtility.RectangleContainsScreenPoint(inventoryDropZone, screenPosition, uiCamera))
            {
                targetMecha.UnequipSkill(sourceSlot.EquippedSlotIndex);
                ClearSelectionAndHidePopup();
                RefreshUI();
            }
        }
    }

    public void CancelSkillDrag()
    {
        currentDraggedSlot = null;
        HideGhost();
    }

    private void HideGhost()
    {
        if (dragGhostImage != null)
            dragGhostImage.gameObject.SetActive(false);
    }

    private void UpdateGhostPosition(Vector2 screenPosition)
    {
        if (dragGhostImage == null || rootCanvas == null) return;

        RectTransform canvasRect = (RectTransform)rootCanvas.transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint))
        {
            dragGhostImage.rectTransform.anchoredPosition = localPoint;
        }
    }

    private int GetEquippedSlotIndexAtPosition(Vector2 screenPosition)
    {
        if (equippedSlots == null) return -1;

        for (int i = 0; i < equippedSlots.Length; i++)
        {
            if (equippedSlots[i] == null) continue;

            if (RectTransformUtility.RectangleContainsScreenPoint(equippedSlots[i].RectTransform, screenPosition, uiCamera))
                return i;
        }

        return -1;
    }

    private bool IsPointerOverSkillSlotWithSkill(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        };

        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, uiRaycastResults);

        for (int i = 0; i < uiRaycastResults.Count; i++)
        {
            SkillSlotUI slot = uiRaycastResults[i].gameObject.GetComponentInParent<SkillSlotUI>();
            if (slot != null && slot.Skill != null)
                return true;
        }

        return false;
    }

    private void ClearSelectionAndHidePopup()
    {
        if (selectedSlot != null)
        {
            selectedSlot.SetSelected(false);
            selectedSlot = null;
        }

        if (infoPopup != null)
            infoPopup.Hide();
    }

    private bool TryGetPointerDown(out Vector2 screenPosition)
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Touchscreen.current != null)
        {
            var touches = UnityEngine.InputSystem.Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.wasPressedThisFrame)
                {
                    screenPosition = touches[i].position.ReadValue();
                    return true;
                }
            }
        }

        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPosition = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            return true;
        }
#else
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase == TouchPhase.Began)
                {
                    screenPosition = Input.GetTouch(i).position;
                    return true;
                }
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            screenPosition = Input.mousePosition;
            return true;
        }
#endif
        screenPosition = default;
        return false;
    }

    private void OnValidate()
    {
        skillsPerRow = Mathf.Max(1, skillsPerRow);

        if (Application.isPlaying && isActiveAndEnabled)
            ApplyGridLayout();
    }
}