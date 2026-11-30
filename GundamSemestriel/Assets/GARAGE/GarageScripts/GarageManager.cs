using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GarageManager : MonoBehaviour
{
    private enum GarageStep
    {
        MainMenu,
        MechaFocus,
        BodyPartSelection,
        SetSelection,
        ItemSelection
    }

    [Serializable]
    public class MechaSlot
    {
        public MechaTestProto mecha;
        public Transform cameraAnchor;
        public Transform customizationAnchor;
    }

    private static readonly int[] MechaCarouselOrder = { 1, 0, 2 };

    [Header("Mode Solo")]
    public bool singleMecha = false;

    [Header("Données & Inventaire")]
    public MechaInventory inventory;
    public MechaSlot[] mechaSlots;

    [Header("Caméra")]
    public Camera mainCamera;
    public Transform mainMenuCameraAnchor;
    public float cameraMoveDuration = 0.45f;
    public float editCameraFOV = 45f;
    public float fovTransitionDuration = 0.35f;
    public bool loopMechaSwitch = true;

    [Header("UI Menu Principal")]
    public RectTransform topButtonsContainer;
    public RectTransform bottomButtonsContainer;
    public GameObject enterCustomizationButton;
    public float uiSlideMargin = 120f;
    public float uiSlideDuration = 0.35f;

    [Header("UI Personnalisation")]
    public MechaFocusInputZone mechaFocusInputZone;
    public GameObject uiBodyPart;
    public GameObject backButton;
    public RectTransform infoButtonContainer;

    [Header("Carousels")]
    public SwipeCarousel setCarousel;
    public SwipeCarousel itemCarousel;
    public bool loopSetCarousel = false;
    public bool loopItemCarousel = false;

    [Header("UI Indications de Swipe")]
    public SwipeHintUI mechaSelectionSwipeHint;
    public SwipeHintUI setCarouselSwipeHint;
    public SwipeHintUI itemCarouselSwipeHint;

    [Header("UI Popups")]
    public SetInfoPopupUI setInfoPopup;
    public ItemInfoPopupUI itemInfoPopup;
    public MechaStatsPopupUI mechaStatsPopup;

    [Header("Overlay")]
    public Image backgroundOverlay;
    public float fadeDuration = 0.4f;

    [Header("Anchors 3D")]
    public Transform torsoAnchor;
    public Transform headAnchor;
    public Transform leftArmAnchor;
    public Transform rightArmAnchor;
    public Transform leftLegAnchor;
    public Transform rightLegAnchor;

    private int currentMechaIndex = 0;
    private GarageStep currentStep = GarageStep.MainMenu;
    private MechaPartType currentPartType;
    private Transform currentAnchor;

    private List<SetData> currentOwnedSets = new List<SetData>();
    private List<ScriptableObject> currentFilteredItems = new List<ScriptableObject>();

    private Vector3[] initialMechaPositions;
    private Quaternion[] initialMechaRotations;

    private float maxAlpha;
    private float defaultFOV;
    private Coroutine fadeCoroutine;
    private Coroutine cameraCoroutine;
    private Coroutine fovCoroutine;
    private Coroutine menuUICoroutine;
    private Coroutine infoButtonCoroutine;
    private Coroutine mechasMoveCoroutine;

    private Vector2 topShownPos;
    private Vector2 bottomShownPos;
    private Vector2 infoButtonShownPos;
    private bool isInfoButtonVisible;

    private int ActiveMechaCount =>
        mechaSlots == null ? 0 : (singleMecha ? Mathf.Min(1, mechaSlots.Length) : mechaSlots.Length);

    private MechaTestProto CurrentMecha =>
        (mechaSlots != null && currentMechaIndex >= 0 && currentMechaIndex < ActiveMechaCount)
            ? mechaSlots[currentMechaIndex].mecha
            : null;

    private int GetMechaIndexFromCarouselPosition(int carouselPos)
    {
        if (mechaSlots != null && mechaSlots.Length == MechaCarouselOrder.Length
            && carouselPos >= 0 && carouselPos < MechaCarouselOrder.Length)
        {
            return MechaCarouselOrder[carouselPos];
        }

        return carouselPos;
    }

    private int GetCarouselPositionFromMechaIndex(int mechaIndex)
    {
        if (mechaSlots != null && mechaSlots.Length == MechaCarouselOrder.Length)
        {
            int pos = Array.IndexOf(MechaCarouselOrder, mechaIndex);
            if (pos >= 0) return pos;
        }

        return mechaIndex;
    }

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null) defaultFOV = mainCamera.fieldOfView;

        if (topButtonsContainer != null) topShownPos = topButtonsContainer.anchoredPosition;
        if (bottomButtonsContainer != null) bottomShownPos = bottomButtonsContainer.anchoredPosition;
        if (infoButtonContainer != null)
        {
            infoButtonShownPos = infoButtonContainer.anchoredPosition;
            HideInfoButtonImmediate();
        }

        ApplySingleMechaState();
        CacheInitialMechaTransforms();

        if (mechaFocusInputZone != null)
        {
            if (!singleMecha)
            {
                mechaFocusInputZone.OnClick += HandleMechaFocusClicked;
                mechaFocusInputZone.OnSwipeLeft += HandleSwipeNextMecha;
                mechaFocusInputZone.OnSwipeRight += HandleSwipePrevMecha;
            }
            mechaFocusInputZone.gameObject.SetActive(false);
        }

        if (setCarousel != null)
        {
            setCarousel.OnItemClicked += HandleSetClicked;
            setCarousel.OnIndexChanged += HandleSetFocused;
            setCarousel.gameObject.SetActive(false);
        }

        if (itemCarousel != null)
        {
            itemCarousel.OnItemClicked += HandleItemClicked;
            itemCarousel.OnIndexChanged += HandleItemFocused;
            itemCarousel.gameObject.SetActive(false);
        }

        if (setInfoPopup != null) setInfoPopup.HideImmediate();
        if (itemInfoPopup != null) itemInfoPopup.HideImmediate();

        if (mechaSelectionSwipeHint != null) mechaSelectionSwipeHint.HideImmediate();
        if (setCarouselSwipeHint != null) setCarouselSwipeHint.HideImmediate();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.HideImmediate();

        if (uiBodyPart != null) uiBodyPart.SetActive(false);
        if (backButton != null) backButton.SetActive(false);
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(true);

        if (backgroundOverlay != null)
        {
            maxAlpha = backgroundOverlay.color.a;
            SetOverlayAlpha(0f);
            backgroundOverlay.gameObject.SetActive(true);
        }

        LoadAllMechasFromData();

        if (mainCamera != null && mainMenuCameraAnchor != null)
        {
            mainCamera.transform.SetPositionAndRotation(
                mainMenuCameraAnchor.position,
                mainMenuCameraAnchor.rotation
            );
        }

        currentStep = GarageStep.MainMenu;
    }

    private void ApplySingleMechaState()
    {
        if (!singleMecha || mechaSlots == null) return;

        for (int i = 1; i < mechaSlots.Length; i++)
        {
            if (mechaSlots[i]?.mecha != null)
            {
                mechaSlots[i].mecha.gameObject.SetActive(false);
            }
        }
    }

    private void CacheInitialMechaTransforms()
    {
        int count = ActiveMechaCount;
        if (count == 0) return;

        initialMechaPositions = new Vector3[count];
        initialMechaRotations = new Quaternion[count];

        for (int i = 0; i < count; i++)
        {
            if (mechaSlots[i]?.mecha != null)
            {
                initialMechaPositions[i] = mechaSlots[i].mecha.transform.position;
                initialMechaRotations[i] = mechaSlots[i].mecha.transform.rotation;
            }
        }
    }

    private void OnDestroy()
    {
        if (mechaFocusInputZone != null)
        {
            mechaFocusInputZone.OnClick -= HandleMechaFocusClicked;
            mechaFocusInputZone.OnSwipeLeft -= HandleSwipeNextMecha;
            mechaFocusInputZone.OnSwipeRight -= HandleSwipePrevMecha;
        }

        if (setCarousel != null)
        {
            setCarousel.OnItemClicked -= HandleSetClicked;
            setCarousel.OnIndexChanged -= HandleSetFocused;
        }

        if (itemCarousel != null)
        {
            itemCarousel.OnItemClicked -= HandleItemClicked;
            itemCarousel.OnIndexChanged -= HandleItemFocused;
        }
    }

    private void LoadAllMechasFromData()
    {
        if (GlobalRuntimeDatas.Instance == null || mechaSlots == null) return;

        int count = Mathf.Min(ActiveMechaCount, GlobalRuntimeDatas.Instance.mechas.Length);
        for (int i = 0; i < count; i++)
        {
            LoadMechaFromData(i);
        }
    }

    private void SaveAllMechasToData()
    {
        if (GlobalRuntimeDatas.Instance == null || mechaSlots == null) return;

        int count = Mathf.Min(ActiveMechaCount, GlobalRuntimeDatas.Instance.mechas.Length);
        for (int i = 0; i < count; i++)
        {
            SaveMechaInData(i);
        }
    }

    private void LoadMechaFromData(int index)
    {
        MechaTestProto target = mechaSlots[index].mecha;
        MechaTestProto source = GlobalRuntimeDatas.Instance.mechas[index];
        if (target == null || source == null) return;

        CopyMechaParts(source, target);
    }

    private void SaveMechaInData(int index)
    {
        MechaTestProto source = mechaSlots[index].mecha;
        MechaTestProto target = GlobalRuntimeDatas.Instance.mechas[index];
        if (source == null || target == null) return;

        CopyMechaParts(source, target);
    }

    private void CopyMechaParts(MechaTestProto from, MechaTestProto to)
    {
        to.EquipPart(MechaPartType.Torse, from.GetEquippedPart(MechaPartType.Torse));
        to.EquipPart(MechaPartType.Tete, from.GetEquippedPart(MechaPartType.Tete));
        to.EquipPart(MechaPartType.BrasGauche, from.GetEquippedPart(MechaPartType.BrasGauche));
        to.EquipPart(MechaPartType.BrasDroit, from.GetEquippedPart(MechaPartType.BrasDroit));
        to.EquipPart(MechaPartType.JambeGauche, from.GetEquippedPart(MechaPartType.JambeGauche));
        to.EquipPart(MechaPartType.JambeDroite, from.GetEquippedPart(MechaPartType.JambeDroite));
    }

    public void GoBattle()
    {
        SaveAllMechasToData();
        SceneManager.LoadScene("Fight");
    }

    public void OpenCustomization()
    {
        if (singleMecha)
        {
            EnterSingleMechaCustomization();
            return;
        }

        EnterMechaFocus(0);
    }

    private void EnterSingleMechaCustomization()
    {
        if (ActiveMechaCount == 0) return;

        currentMechaIndex = 0;
        currentStep = GarageStep.BodyPartSelection;

        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(false);
        if (mechaFocusInputZone != null) mechaFocusInputZone.gameObject.SetActive(false);
        if (mechaSelectionSwipeHint != null) mechaSelectionSwipeHint.HideImmediate();
        if (uiBodyPart != null) uiBodyPart.SetActive(true);
        if (backButton != null) backButton.SetActive(true);

        SlideMainMenuUI(show: false);
        UpdateInfoButtonVisibility();
        MoveMechasToCustomization(toCustomization: true);
        FocusCameraOnCurrentMecha();
        TransitionFOVTo(editCameraFOV);
        SyncStatsPopupTarget();
    }

    public void EnterMechaFocus(int mechaIndex)
    {
        if (singleMecha)
        {
            EnterSingleMechaCustomization();
            return;
        }

        if (mechaSlots == null || mechaIndex < 0 || mechaIndex >= mechaSlots.Length) return;

        currentMechaIndex = mechaIndex;
        currentStep = GarageStep.MechaFocus;

        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(false);
        if (uiBodyPart != null) uiBodyPart.SetActive(false);
        if (backButton != null) backButton.SetActive(true);
        if (mechaFocusInputZone != null) mechaFocusInputZone.gameObject.SetActive(true);

        SlideMainMenuUI(show: false);
        UpdateInfoButtonVisibility();
        MoveMechasToCustomization(toCustomization: true);
        FocusCameraOnCurrentMecha();
        TransitionFOVTo(defaultFOV);
        SyncStatsPopupTarget();

        if (mechaSelectionSwipeHint != null)
        {
            int carouselPos = GetCarouselPositionFromMechaIndex(currentMechaIndex);
            mechaSelectionSwipeHint.UpdateArrows(carouselPos, mechaSlots.Length, loopMechaSwitch, instant: true);
            mechaSelectionSwipeHint.Show();
        }
    }

    private void HandleSwipeNextMecha() => SwitchMecha(1);
    private void HandleSwipePrevMecha() => SwitchMecha(-1);

    private void SwitchMecha(int direction)
    {
        if (singleMecha) return;
        if (currentStep != GarageStep.MechaFocus) return;
        if (mechaSlots == null || mechaSlots.Length <= 1) return;

        int currentCarouselPos = GetCarouselPositionFromMechaIndex(currentMechaIndex);
        int nextCarouselPos = currentCarouselPos + direction;

        if (loopMechaSwitch)
        {
            nextCarouselPos = (nextCarouselPos + mechaSlots.Length) % mechaSlots.Length;
        }
        else
        {
            nextCarouselPos = Mathf.Clamp(nextCarouselPos, 0, mechaSlots.Length - 1);
            if (nextCarouselPos == currentCarouselPos) return;
        }

        currentMechaIndex = GetMechaIndexFromCarouselPosition(nextCarouselPos);
        FocusCameraOnCurrentMecha();
        SyncStatsPopupTarget();

        if (mechaSelectionSwipeHint != null)
            mechaSelectionSwipeHint.UpdateArrows(nextCarouselPos, mechaSlots.Length, loopMechaSwitch);
    }

    private void HandleMechaFocusClicked()
    {
        if (singleMecha || currentStep != GarageStep.MechaFocus) return;

        currentStep = GarageStep.BodyPartSelection;

        if (mechaFocusInputZone != null) mechaFocusInputZone.gameObject.SetActive(false);
        if (mechaSelectionSwipeHint != null) mechaSelectionSwipeHint.Hide();
        if (uiBodyPart != null) uiBodyPart.SetActive(true);

        UpdateInfoButtonVisibility();
        TransitionFOVTo(editCameraFOV);
    }

    private void ReturnToMainMenu()
    {
        currentStep = GarageStep.MainMenu;

        if (mechaFocusInputZone != null) mechaFocusInputZone.gameObject.SetActive(false);
        if (mechaSelectionSwipeHint != null) mechaSelectionSwipeHint.Hide();
        if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.Hide();
        if (uiBodyPart != null) uiBodyPart.SetActive(false);
        if (backButton != null) backButton.SetActive(false);
        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(true);

        SlideMainMenuUI(show: true);
        UpdateInfoButtonVisibility();
        MoveMechasToCustomization(toCustomization: false);
        MoveCameraTo(mainMenuCameraAnchor);
        TransitionFOVTo(defaultFOV);
    }

    private void MoveMechasToCustomization(bool toCustomization)
    {
        if (ActiveMechaCount == 0) return;

        if (mechasMoveCoroutine != null) StopCoroutine(mechasMoveCoroutine);
        mechasMoveCoroutine = StartCoroutine(MoveMechasRoutine(toCustomization));
    }

    private IEnumerator MoveMechasRoutine(bool toCustomization)
    {
        int count = ActiveMechaCount;
        Vector3[] startPositions = new Vector3[count];
        Quaternion[] startRotations = new Quaternion[count];
        Vector3[] targetPositions = new Vector3[count];
        Quaternion[] targetRotations = new Quaternion[count];

        for (int i = 0; i < count; i++)
        {
            MechaSlot slot = mechaSlots[i];
            if (slot?.mecha == null) continue;

            startPositions[i] = slot.mecha.transform.position;
            startRotations[i] = slot.mecha.transform.rotation;

            if (toCustomization)
            {
                Transform target = slot.customizationAnchor;
                targetPositions[i] = target != null ? target.position : initialMechaPositions[i];
                targetRotations[i] = target != null ? target.rotation : initialMechaRotations[i];
            }
            else
            {
                targetPositions[i] = initialMechaPositions[i];
                targetRotations[i] = initialMechaRotations[i];
            }
        }

        float elapsed = 0f;
        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = cameraMoveDuration > 0f ? Mathf.Clamp01(elapsed / cameraMoveDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            for (int i = 0; i < count; i++)
            {
                if (mechaSlots[i]?.mecha == null) continue;

                mechaSlots[i].mecha.transform.SetPositionAndRotation(
                    Vector3.Lerp(startPositions[i], targetPositions[i], easedT),
                    Quaternion.Slerp(startRotations[i], targetRotations[i], easedT)
                );
            }

            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            if (mechaSlots[i]?.mecha == null) continue;

            mechaSlots[i].mecha.transform.SetPositionAndRotation(
                targetPositions[i],
                targetRotations[i]
            );
        }

        mechasMoveCoroutine = null;
    }

    private void FocusCameraOnCurrentMecha()
    {
        if (mechaSlots == null || currentMechaIndex < 0 || currentMechaIndex >= ActiveMechaCount) return;

        MoveCameraTo(mechaSlots[currentMechaIndex].cameraAnchor);
    }

    private void SyncStatsPopupTarget()
    {
        if (mechaStatsPopup != null && CurrentMecha != null)
        {
            mechaStatsPopup.SetTargetMecha(CurrentMecha);
        }
    }

    public void SelectBodyPart(MechaPartType partToLoad)
    {
        if (CurrentMecha == null) return;

        currentPartType = partToLoad;
        currentAnchor = GetAnchorForPart(partToLoad);

        if (currentAnchor == null)
        {
            Debug.LogWarning("Anchor pas assigné !");
            return;
        }

        OpenSetCarousel();
    }

    private void OpenSetCarousel()
    {
        if (itemInfoPopup != null) itemInfoPopup.Hide();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.Hide();
        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();

        List<SetData> rawOwnedSets = inventory.GetOwnedSetsForPart(currentPartType);
        currentOwnedSets.Clear();
        List<GameObject> setPrefabs = new List<GameObject>();

        foreach (SetData set in rawOwnedSets)
        {
            GameObject prefab = set.GetPrefab(currentPartType);
            if (prefab != null)
            {
                currentOwnedSets.Add(set);
                setPrefabs.Add(prefab);
            }
        }

        if (setPrefabs.Count == 0) return;

        int startIndex = 0;
        SetData equippedSet = GetSetFromData(CurrentMecha.GetEquippedPart(currentPartType));
        if (equippedSet != null)
        {
            int foundIndex = currentOwnedSets.IndexOf(equippedSet);
            if (foundIndex != -1) startIndex = foundIndex;
        }

        currentStep = GarageStep.SetSelection;
        UpdateInfoButtonVisibility();

        uiBodyPart.SetActive(false);
        itemCarousel.ClearCarousel();
        itemCarousel.gameObject.SetActive(false);

        setCarousel.gameObject.SetActive(true);
        setCarousel.LoadNewPrefabs(setPrefabs, currentAnchor, startIndex);

        if (setCarouselSwipeHint != null)
        {
            setCarouselSwipeHint.UpdateArrows(startIndex, currentOwnedSets.Count, loopSetCarousel, instant: true);
            setCarouselSwipeHint.Show();
        }

        FadeOverlayTo(maxAlpha);
    }

    private void HandleSetFocused(int setIndex)
    {
        if (setCarouselSwipeHint != null)
            setCarouselSwipeHint.UpdateArrows(setIndex, currentOwnedSets.Count, loopSetCarousel);

        if (setInfoPopup == null || CurrentMecha == null) return;
        if (setIndex < 0 || setIndex >= currentOwnedSets.Count) return;

        SetData focusedSet = currentOwnedSets[setIndex];
        int currentCount = CurrentMecha.GetEquippedSetCount(focusedSet);

        SetData equippedSlotSet = GetSetFromData(CurrentMecha.GetEquippedPart(currentPartType));
        int projectedCount = (equippedSlotSet == focusedSet) ? currentCount : currentCount + 1;

        setInfoPopup.ShowOrRefresh(focusedSet, currentCount, projectedCount);
    }

    private void HandleSetClicked(int setIndex)
    {
        SetData selectedSet = currentOwnedSets[setIndex];
        currentFilteredItems = inventory.GetItemsByPartAndSet(currentPartType, selectedSet);

        if (currentFilteredItems.Count == 0) return;

        GameObject partPrefab = selectedSet.GetPrefab(currentPartType);
        List<GameObject> itemPrefabs = new List<GameObject>();
        for (int i = 0; i < currentFilteredItems.Count; i++)
        {
            itemPrefabs.Add(partPrefab);
        }

        int startIndex = 0;
        ScriptableObject equippedPart = CurrentMecha.GetEquippedPart(currentPartType);
        if (equippedPart != null)
        {
            int foundIndex = currentFilteredItems.IndexOf(equippedPart);
            if (foundIndex != -1) startIndex = foundIndex;
        }

        currentStep = GarageStep.ItemSelection;
        UpdateInfoButtonVisibility();

        if (setInfoPopup != null) setInfoPopup.Hide();
        if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();

        setCarousel.ClearCarousel();
        setCarousel.gameObject.SetActive(false);

        itemCarousel.gameObject.SetActive(true);
        itemCarousel.LoadNewPrefabs(itemPrefabs, currentAnchor, startIndex);

        if (itemCarouselSwipeHint != null)
        {
            itemCarouselSwipeHint.UpdateArrows(startIndex, currentFilteredItems.Count, loopItemCarousel, instant: true);
            itemCarouselSwipeHint.Show();
        }
    }

    private void HandleItemFocused(int itemIndex)
    {
        if (itemCarouselSwipeHint != null)
            itemCarouselSwipeHint.UpdateArrows(itemIndex, currentFilteredItems.Count, loopItemCarousel);

        if (itemInfoPopup == null || CurrentMecha == null) return;
        if (itemIndex < 0 || itemIndex >= currentFilteredItems.Count) return;

        ScriptableObject focusedItem = currentFilteredItems[itemIndex];
        EntityRuntimeData currentStats = CurrentMecha.GetCalculatedStats();
        EntityRuntimeData simulatedStats = CurrentMecha.GetSimulatedStats(currentPartType, focusedItem);

        itemInfoPopup.ShowOrRefresh(currentStats, simulatedStats, focusedItem, currentPartType);
    }

    private void HandleItemClicked(int itemIndex)
    {
        ScriptableObject selectedData = currentFilteredItems[itemIndex];

        CurrentMecha.EquipPart(currentPartType, selectedData);

        if (itemInfoPopup != null) itemInfoPopup.Hide();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.Hide();

        itemCarousel.ClearCarousel();
        itemCarousel.gameObject.SetActive(false);
        uiBodyPart.SetActive(true);

        currentStep = GarageStep.BodyPartSelection;
        UpdateInfoButtonVisibility();
        FadeOverlayTo(0f);

        CurrentMecha.DisplayCalculatedStats();
    }

    public void GoBack()
    {
        switch (currentStep)
        {
            case GarageStep.ItemSelection:
                OpenSetCarousel();
                break;

            case GarageStep.SetSelection:
                if (setInfoPopup != null) setInfoPopup.Hide();
                if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();
                setCarousel.ClearCarousel();
                setCarousel.gameObject.SetActive(false);
                uiBodyPart.SetActive(true);
                currentStep = GarageStep.BodyPartSelection;
                UpdateInfoButtonVisibility();
                FadeOverlayTo(0f);
                break;

            case GarageStep.BodyPartSelection:
                if (singleMecha)
                {
                    ReturnToMainMenu();
                    break;
                }

                if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();
                uiBodyPart.SetActive(false);
                if (mechaFocusInputZone != null) mechaFocusInputZone.gameObject.SetActive(true);
                currentStep = GarageStep.MechaFocus;
                UpdateInfoButtonVisibility();
                TransitionFOVTo(defaultFOV);
                if (mechaSelectionSwipeHint != null)
                {
                    int carouselPos = GetCarouselPositionFromMechaIndex(currentMechaIndex);
                    mechaSelectionSwipeHint.UpdateArrows(carouselPos, mechaSlots.Length, loopMechaSwitch, instant: true);
                    mechaSelectionSwipeHint.Show();
                }
                break;

            case GarageStep.MechaFocus:
                ReturnToMainMenu();
                break;
        }
    }

    private bool ShouldShowInfoButton() => currentStep == GarageStep.BodyPartSelection;

    private void UpdateInfoButtonVisibility()
    {
        SlideInfoButton(ShouldShowInfoButton());
    }

    private Vector2 GetInfoButtonHiddenPos()
    {
        float offset = infoButtonContainer != null ? infoButtonContainer.rect.height + uiSlideMargin : 0f;
        return infoButtonShownPos + Vector2.down * offset;
    }

    private void HideInfoButtonImmediate()
    {
        if (infoButtonContainer == null) return;

        if (infoButtonCoroutine != null)
        {
            StopCoroutine(infoButtonCoroutine);
            infoButtonCoroutine = null;
        }

        isInfoButtonVisible = false;
        infoButtonContainer.anchoredPosition = GetInfoButtonHiddenPos();
        infoButtonContainer.gameObject.SetActive(false);
    }

    private void SlideInfoButton(bool show)
    {
        if (infoButtonContainer == null || isInfoButtonVisible == show) return;

        isInfoButtonVisible = show;

        if (infoButtonCoroutine != null) StopCoroutine(infoButtonCoroutine);
        infoButtonCoroutine = StartCoroutine(SlideInfoButtonRoutine(show));
    }

    private IEnumerator SlideInfoButtonRoutine(bool show)
    {
        if (show && !infoButtonContainer.gameObject.activeSelf)
        {
            infoButtonContainer.gameObject.SetActive(true);
            infoButtonContainer.anchoredPosition = GetInfoButtonHiddenPos();
        }

        Vector2 startPos = infoButtonContainer.anchoredPosition;
        Vector2 targetPos = show ? infoButtonShownPos : GetInfoButtonHiddenPos();

        float elapsed = 0f;
        while (elapsed < uiSlideDuration)
        {
            elapsed += Time.deltaTime;
            float t = uiSlideDuration > 0f ? Mathf.Clamp01(elapsed / uiSlideDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            infoButtonContainer.anchoredPosition = Vector2.Lerp(startPos, targetPos, easedT);
            yield return null;
        }

        infoButtonContainer.anchoredPosition = targetPos;
        if (!show) infoButtonContainer.gameObject.SetActive(false);

        infoButtonCoroutine = null;
    }

    private void MoveCameraTo(Transform targetAnchor)
    {
        if (mainCamera == null || targetAnchor == null) return;

        if (cameraCoroutine != null) StopCoroutine(cameraCoroutine);
        cameraCoroutine = StartCoroutine(MoveCameraRoutine(targetAnchor));
    }

    private IEnumerator MoveCameraRoutine(Transform targetAnchor)
    {
        Vector3 startPos = mainCamera.transform.position;
        Quaternion startRot = mainCamera.transform.rotation;
        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = cameraMoveDuration > 0f ? Mathf.Clamp01(elapsed / cameraMoveDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            mainCamera.transform.position = Vector3.Lerp(startPos, targetAnchor.position, easedT);
            mainCamera.transform.rotation = Quaternion.Slerp(startRot, targetAnchor.rotation, easedT);
            yield return null;
        }

        mainCamera.transform.SetPositionAndRotation(targetAnchor.position, targetAnchor.rotation);
        cameraCoroutine = null;
    }

    private void TransitionFOVTo(float targetFOV)
    {
        if (mainCamera == null) return;

        if (fovCoroutine != null) StopCoroutine(fovCoroutine);
        fovCoroutine = StartCoroutine(TransitionFOVRoutine(targetFOV));
    }

    private IEnumerator TransitionFOVRoutine(float targetFOV)
    {
        float startFOV = mainCamera.fieldOfView;
        float elapsed = 0f;

        while (elapsed < fovTransitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = fovTransitionDuration > 0f ? Mathf.Clamp01(elapsed / fovTransitionDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            mainCamera.fieldOfView = Mathf.Lerp(startFOV, targetFOV, easedT);
            yield return null;
        }

        mainCamera.fieldOfView = targetFOV;
        fovCoroutine = null;
    }

    private void SlideMainMenuUI(bool show)
    {
        if (menuUICoroutine != null) StopCoroutine(menuUICoroutine);
        menuUICoroutine = StartCoroutine(SlideMainMenuUIRoutine(show));
    }

    private IEnumerator SlideMainMenuUIRoutine(bool show)
    {
        if (show)
        {
            if (topButtonsContainer != null) topButtonsContainer.gameObject.SetActive(true);
            if (bottomButtonsContainer != null) bottomButtonsContainer.gameObject.SetActive(true);
        }

        Vector2 topStart = topButtonsContainer != null ? topButtonsContainer.anchoredPosition : Vector2.zero;
        Vector2 bottomStart = bottomButtonsContainer != null ? bottomButtonsContainer.anchoredPosition : Vector2.zero;

        float topOffset = topButtonsContainer != null ? topButtonsContainer.rect.height + uiSlideMargin : 0f;
        float bottomOffset = bottomButtonsContainer != null ? bottomButtonsContainer.rect.height + uiSlideMargin : 0f;

        Vector2 topTarget = show ? topShownPos : topShownPos + Vector2.up * topOffset;
        Vector2 bottomTarget = show ? bottomShownPos : bottomShownPos + Vector2.down * bottomOffset;

        float elapsed = 0f;
        while (elapsed < uiSlideDuration)
        {
            elapsed += Time.deltaTime;
            float t = uiSlideDuration > 0f ? Mathf.Clamp01(elapsed / uiSlideDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            if (topButtonsContainer != null)
                topButtonsContainer.anchoredPosition = Vector2.Lerp(topStart, topTarget, easedT);

            if (bottomButtonsContainer != null)
                bottomButtonsContainer.anchoredPosition = Vector2.Lerp(bottomStart, bottomTarget, easedT);

            yield return null;
        }

        if (topButtonsContainer != null)
        {
            topButtonsContainer.anchoredPosition = topTarget;
            if (!show) topButtonsContainer.gameObject.SetActive(false);
        }

        if (bottomButtonsContainer != null)
        {
            bottomButtonsContainer.anchoredPosition = bottomTarget;
            if (!show) bottomButtonsContainer.gameObject.SetActive(false);
        }

        menuUICoroutine = null;
    }

    private Transform GetAnchorForPart(MechaPartType partType)
    {
        switch (partType)
        {
            case MechaPartType.Torse: return torsoAnchor;
            case MechaPartType.Tete: return headAnchor;
            case MechaPartType.BrasGauche: return leftArmAnchor;
            case MechaPartType.BrasDroit: return rightArmAnchor;
            case MechaPartType.JambeGauche: return leftLegAnchor;
            case MechaPartType.JambeDroite: return rightLegAnchor;
            default: return null;
        }
    }

    private SetData GetSetFromData(ScriptableObject data)
    {
        if (data is MechaBaseData bd) return bd.Set;
        if (data is ModuleData md) return md.Set;
        return null;
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (backgroundOverlay == null) return;
        Color c = backgroundOverlay.color;
        c.a = alpha;
        backgroundOverlay.color = c;
    }

    private void FadeOverlayTo(float targetAlpha)
    {
        if (backgroundOverlay == null) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = backgroundOverlay.color.a;
        float timeElapsed = 0f;

        while (timeElapsed < fadeDuration)
        {
            timeElapsed += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, timeElapsed / fadeDuration);
            SetOverlayAlpha(newAlpha);
            yield return null;
        }

        SetOverlayAlpha(targetAlpha);
    }

    public void LoadTorso() => SelectBodyPart(MechaPartType.Torse);
    public void LoadHead() => SelectBodyPart(MechaPartType.Tete);
    public void LoadLeftArm() => SelectBodyPart(MechaPartType.BrasGauche);
    public void LoadRightArm() => SelectBodyPart(MechaPartType.BrasDroit);
    public void LoadLeftLeg() => SelectBodyPart(MechaPartType.JambeGauche);
    public void LoadRightLeg() => SelectBodyPart(MechaPartType.JambeDroite);
}