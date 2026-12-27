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
        MissionSelection,
        GachaMenu,
        BodyPartSelection,
        SetSelection,
        ItemSelection,
        SkillSelection
    }

    [Header("Données & Inventaire")]
    public MechaInventory inventory;
    public MechaTestProto mecha;

    [Header("Caméra & Position Mecha")]
    public Camera mainCamera;
    public Transform mainMenuCameraAnchor;
    public Transform customizationCameraAnchor;
    public Transform mechaCustomizationAnchor;
    public float cameraMoveDuration = 0.45f;
    public float editCameraFOV = 45f;
    public float fovTransitionDuration = 0.35f;

    [Header("UI Menu Principal")]
    public RectTransform topButtonsContainer;
    public RectTransform bottomButtonsContainer;
    public GameObject enterCustomizationButton;
    public Button openGachaButton;
    public MissionListUI missionListMenu;
    public GachaBannerListUI gachaBannerListMenu;
    public float uiSlideMargin = 120f;
    public float uiSlideDuration = 0.35f;

    [Header("UI Personnalisation")]
    public GameObject uiBodyPart;
    public GameObject skillButton;
    public SkillEquipMenuUI skillEquipMenu;
    public PaletteMenuUI paletteMenu;
    public GameObject backButton;
    public RectTransform infoButtonContainer;

    [Header("Carousels")]
    public SwipeCarousel setCarousel;
    public SwipeCarousel itemCarousel;
    public bool loopSetCarousel = false;
    public bool loopItemCarousel = false;

    [Header("UI Indications de Swipe")]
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

    [Header("LOCKERS")]
    public ButtonLocker SkillsLocker;
    public ButtonLocker MainCustoNotifLock;
    public ButtonLocker PaletteLockerrr;

    private GarageStep currentStep = GarageStep.MainMenu;
    private MechaPartType currentPartType;
    private Transform currentAnchor;

    private List<SetData> currentOwnedSets = new List<SetData>();
    private List<ScriptableObject> currentFilteredItems = new List<ScriptableObject>();

    private Vector3 initialMechaPosition;
    private Quaternion initialMechaRotation;

    private float maxAlpha;
    private float defaultFOV;
    private Coroutine fadeCoroutine;
    private Coroutine cameraCoroutine;
    private Coroutine fovCoroutine;
    private Coroutine menuUICoroutine;
    private Coroutine infoButtonCoroutine;
    private Coroutine mechaMoveCoroutine;

    private Vector2 topShownPos;
    private Vector2 bottomShownPos;
    private Vector2 infoButtonShownPos;
    private bool isInfoButtonVisible;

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

        if (missionListMenu != null)
        {
            missionListMenu.OnMissionSelected += HandleMissionSelected;
            missionListMenu.HideImmediate();
        }

        if (gachaBannerListMenu != null)
        {
            gachaBannerListMenu.OnRewardPulled += HandleGachaRewardPulled;
            gachaBannerListMenu.HideImmediate();
        }

        SetGachaButtonInteractable(true);

        CacheInitialMechaTransform();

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

        if (setCarouselSwipeHint != null) setCarouselSwipeHint.HideImmediate();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.HideImmediate();

        SetBodyPartUIVisible(false);
        if (skillEquipMenu != null) skillEquipMenu.HideImmediate();
        if (backButton != null) backButton.SetActive(false);
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(true);

        if (backgroundOverlay != null)
        {
            maxAlpha = backgroundOverlay.color.a;
            SetOverlayAlpha(0f);
            backgroundOverlay.gameObject.SetActive(true);
        }

        LoadMechaFromData();

        if (mainCamera != null && mainMenuCameraAnchor != null)
        {
            mainCamera.transform.SetPositionAndRotation(
                mainMenuCameraAnchor.position,
                mainMenuCameraAnchor.rotation
            );
        }

        if (paletteMenu != null)
        {
            paletteMenu.OnPaletteSelected += HandlePaletteSelected;
            if (inventory != null)
                paletteMenu.Populate(inventory.palettes);
            paletteMenu.HideImmediate();
        }

        if (infoButtonContainer != null)
        {
            foreach (Button btn in infoButtonContainer.GetComponentsInChildren<Button>(true))
            {
                btn.onClick.AddListener(HandleOtherMenuButtonClicked);
            }
        }

        if (SkillsLocker != null)
        {
            if (GlobalRuntimeDatas.Instance.areSkillsUnlocked)
                SkillsLocker.Unlock(!GlobalRuntimeDatas.Instance.skillsCheckedOneTime);
            else
                SkillsLocker.Lock();

            SkillsLocker.OnNotificationDismissed += () => GlobalRuntimeDatas.Instance.skillsCheckedOneTime = true;
        }

        if (PaletteLockerrr != null)
        {
            if (GlobalRuntimeDatas.Instance.arePalettesUnlocked)
                PaletteLockerrr.Unlock(!GlobalRuntimeDatas.Instance.palettesCheckedOneTime);
            else
                PaletteLockerrr.Lock();

            PaletteLockerrr.OnNotificationDismissed += () => GlobalRuntimeDatas.Instance.palettesCheckedOneTime = true;
        }

        if (MainCustoNotifLock != null)
        {
            MainCustoNotifLock.Unlock(!GlobalRuntimeDatas.Instance.custoCheckedOneTime);
            MainCustoNotifLock.OnNotificationDismissed += () => GlobalRuntimeDatas.Instance.custoCheckedOneTime = true;
        }

        currentStep = GarageStep.MainMenu;
    }

    private void OnDestroy()
    {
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

        if (missionListMenu != null)
            missionListMenu.OnMissionSelected -= HandleMissionSelected;

        if (gachaBannerListMenu != null)
            gachaBannerListMenu.OnRewardPulled -= HandleGachaRewardPulled;

        if (paletteMenu != null)
            paletteMenu.OnPaletteSelected -= HandlePaletteSelected;

        if (infoButtonContainer != null)
        {
            foreach (Button btn in infoButtonContainer.GetComponentsInChildren<Button>(true))
            {
                btn.onClick.RemoveListener(HandleOtherMenuButtonClicked);
            }
        }
    }

    private void CacheInitialMechaTransform()
    {
        if (mecha == null) return;

        initialMechaPosition = mecha.transform.position;
        initialMechaRotation = mecha.transform.rotation;
    }

    private void LoadMechaFromData()
    {
        if (mecha == null || GlobalRuntimeDatas.Instance == null) return;
        if (GlobalRuntimeDatas.Instance.mechas == null || GlobalRuntimeDatas.Instance.mechas.Length == 0) return;

        MechaTestProto source = GlobalRuntimeDatas.Instance.mechas[0];
        if (source == null) return;

        CopyMechaParts(source, mecha);
    }

    private void SaveMechaToData()
    {
        if (mecha == null || GlobalRuntimeDatas.Instance == null) return;
        if (GlobalRuntimeDatas.Instance.mechas == null || GlobalRuntimeDatas.Instance.mechas.Length == 0) return;

        MechaTestProto target = GlobalRuntimeDatas.Instance.mechas[0];
        if (target == null) return;

        CopyMechaParts(mecha, target);
    }

    private void CopyMechaParts(MechaTestProto from, MechaTestProto to)
    {
        to.EquipPart(MechaPartType.Torse, from.GetEquippedPart(MechaPartType.Torse));
        to.EquipPart(MechaPartType.Tete, from.GetEquippedPart(MechaPartType.Tete));
        to.EquipPart(MechaPartType.BrasGauche, from.GetEquippedPart(MechaPartType.BrasGauche));
        to.EquipPart(MechaPartType.BrasDroit, from.GetEquippedPart(MechaPartType.BrasDroit));
        to.EquipPart(MechaPartType.JambeGauche, from.GetEquippedPart(MechaPartType.JambeGauche));
        to.EquipPart(MechaPartType.JambeDroite, from.GetEquippedPart(MechaPartType.JambeDroite));

        to.ApplyColorPalette(from.EquippedPalette);
    }

    public void GoBattle()
    {
        SaveMechaToData();
        SceneManager.LoadScene("Fight");
    }

    public void OpenMissionSelection()
    {
        if (currentStep != GarageStep.MainMenu) return;

        currentStep = GarageStep.MissionSelection;

        SetGachaButtonInteractable(false);
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(false);
        if (gachaBannerListMenu != null) gachaBannerListMenu.HideImmediate();
        SetBodyPartUIVisible(false);
        if (skillEquipMenu != null) skillEquipMenu.HideImmediate();
        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();
        if (backButton != null) backButton.SetActive(true);

        SlideMainMenuUI(show: false);
        UpdateInfoButtonVisibility();
        FadeOverlayTo(maxAlpha);

        if (missionListMenu != null) missionListMenu.Show();
    }

    private void HandleMissionSelected(MissionData selectedMission)
    {
        if (selectedMission == null) return;

        if (GlobalRuntimeDatas.Instance != null)
            GlobalRuntimeDatas.Instance.selectedMission = selectedMission;

        GoBattle();
    }

    public void OpenGachaMenu()
    {
        if (currentStep != GarageStep.MainMenu) return;

        currentStep = GarageStep.GachaMenu;

        SetGachaButtonInteractable(false);
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(false);
        if (missionListMenu != null) missionListMenu.HideImmediate();
        SetBodyPartUIVisible(false);
        if (skillEquipMenu != null) skillEquipMenu.HideImmediate();
        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();
        if (backButton != null) backButton.SetActive(true);

        SlideMainMenuUI(show: false);
        UpdateInfoButtonVisibility();
        FadeOverlayTo(maxAlpha);

        if (gachaBannerListMenu != null) gachaBannerListMenu.Show();
    }

    private void HandleGachaRewardPulled(GachaBannerData banner, GachaRewardEntry reward)
    {
        if (reward.Reward is ColorPaletteData && paletteMenu != null && inventory != null)
        {
            paletteMenu.Populate(inventory.palettes);
        }
    }

    private void SetGachaButtonInteractable(bool interactable)
    {
        if (openGachaButton != null)
            openGachaButton.interactable = interactable;
    }

    public void OpenCustomization()
    {
        if (mecha == null || currentStep != GarageStep.MainMenu) return;

        currentStep = GarageStep.BodyPartSelection;

        SetGachaButtonInteractable(false);
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(false);
        if (skillEquipMenu != null) skillEquipMenu.HideImmediate();
        SetBodyPartUIVisible(true);
        if (backButton != null) backButton.SetActive(true);

        if (missionListMenu != null) missionListMenu.HideImmediate();
        if (gachaBannerListMenu != null) gachaBannerListMenu.HideImmediate();

        SlideMainMenuUI(show: false);
        UpdateInfoButtonVisibility();
        MoveMechaToCustomization(toCustomization: true);
        MoveCameraTo(customizationCameraAnchor);
        TransitionFOVTo(editCameraFOV);
        SyncStatsPopupTarget();
    }

    public void OpenSkillSelection()
    {
        if (mecha == null || currentStep != GarageStep.BodyPartSelection) return;

        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();

        currentStep = GarageStep.SkillSelection;
        UpdateInfoButtonVisibility();

        SetBodyPartUIVisible(false);
        if (skillEquipMenu != null) skillEquipMenu.Show();
    }

    private void ReturnToMainMenu()
    {
        currentStep = GarageStep.MainMenu;

        if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.Hide();
        if (skillEquipMenu != null) skillEquipMenu.HideImmediate();
        SetBodyPartUIVisible(false);
        if (backButton != null) backButton.SetActive(false);
        if (mechaStatsPopup != null && mechaStatsPopup.IsOpen) mechaStatsPopup.Close();
        if (enterCustomizationButton != null) enterCustomizationButton.SetActive(true);
        SetGachaButtonInteractable(true);

        if (missionListMenu != null) missionListMenu.Hide();
        if (gachaBannerListMenu != null) gachaBannerListMenu.Hide();
        FadeOverlayTo(0f);

        SlideMainMenuUI(show: true);
        UpdateInfoButtonVisibility();
        MoveMechaToCustomization(toCustomization: false);
        MoveCameraTo(mainMenuCameraAnchor);
        TransitionFOVTo(defaultFOV);
    }

    private void SetBodyPartUIVisible(bool visible)
    {
        if (uiBodyPart != null) uiBodyPart.SetActive(visible);
        if (skillButton != null) skillButton.SetActive(visible);
    }

    private void MoveMechaToCustomization(bool toCustomization)
    {
        if (mecha == null) return;

        if (mechaMoveCoroutine != null) StopCoroutine(mechaMoveCoroutine);
        mechaMoveCoroutine = StartCoroutine(MoveMechaRoutine(toCustomization));
    }

    private IEnumerator MoveMechaRoutine(bool toCustomization)
    {
        Vector3 startPos = mecha.transform.position;
        Quaternion startRot = mecha.transform.rotation;

        Vector3 targetPos = (toCustomization && mechaCustomizationAnchor != null)
            ? mechaCustomizationAnchor.position
            : initialMechaPosition;
        Quaternion targetRot = (toCustomization && mechaCustomizationAnchor != null)
            ? mechaCustomizationAnchor.rotation
            : initialMechaRotation;

        float elapsed = 0f;
        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = cameraMoveDuration > 0f ? Mathf.Clamp01(elapsed / cameraMoveDuration) : 1f;
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            mecha.transform.SetPositionAndRotation(
                Vector3.Lerp(startPos, targetPos, easedT),
                Quaternion.Slerp(startRot, targetRot, easedT)
            );

            yield return null;
        }

        mecha.transform.SetPositionAndRotation(targetPos, targetRot);
        mechaMoveCoroutine = null;
    }

    private void SyncStatsPopupTarget()
    {
        if (mechaStatsPopup != null && mecha != null)
        {
            mechaStatsPopup.SetTargetMecha(mecha);
        }
    }

    public void SelectBodyPart(MechaPartType partToLoad)
    {
        if (mecha == null) return;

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
        if (inventory == null || mecha == null) return;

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
        SetData equippedSet = GetSetFromData(mecha.GetEquippedPart(currentPartType));
        if (equippedSet != null)
        {
            int foundIndex = currentOwnedSets.IndexOf(equippedSet);
            if (foundIndex != -1) startIndex = foundIndex;
        }

        currentStep = GarageStep.SetSelection;
        UpdateInfoButtonVisibility();

        SetBodyPartUIVisible(false);
        if (itemCarousel != null)
        {
            itemCarousel.ClearCarousel();
            itemCarousel.gameObject.SetActive(false);
        }

        if (setCarousel != null)
        {
            setCarousel.gameObject.SetActive(true);
            setCarousel.LoadNewPrefabs(setPrefabs, currentAnchor, startIndex);
        }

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

        if (setInfoPopup == null || mecha == null) return;
        if (setIndex < 0 || setIndex >= currentOwnedSets.Count) return;

        SetData focusedSet = currentOwnedSets[setIndex];
        int currentCount = mecha.GetEquippedSetCount(focusedSet);

        SetData equippedSlotSet = GetSetFromData(mecha.GetEquippedPart(currentPartType));
        int projectedCount = (equippedSlotSet == focusedSet) ? currentCount : currentCount + 1;

        setInfoPopup.ShowOrRefresh(focusedSet, currentCount, projectedCount);
    }

    private void HandleSetClicked(int setIndex)
    {
        if (inventory == null || mecha == null) return;
        if (setIndex < 0 || setIndex >= currentOwnedSets.Count) return;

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
        ScriptableObject equippedPart = mecha.GetEquippedPart(currentPartType);
        if (equippedPart != null)
        {
            int foundIndex = currentFilteredItems.IndexOf(equippedPart);
            if (foundIndex != -1) startIndex = foundIndex;
        }

        currentStep = GarageStep.ItemSelection;
        UpdateInfoButtonVisibility();

        if (setInfoPopup != null) setInfoPopup.Hide();
        if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();

        if (setCarousel != null)
        {
            setCarousel.ClearCarousel();
            setCarousel.gameObject.SetActive(false);
        }

        if (itemCarousel != null)
        {
            itemCarousel.gameObject.SetActive(true);
            itemCarousel.LoadNewPrefabs(itemPrefabs, currentAnchor, startIndex);
        }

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

        if (itemInfoPopup == null || mecha == null) return;
        if (itemIndex < 0 || itemIndex >= currentFilteredItems.Count) return;

        ScriptableObject focusedItem = currentFilteredItems[itemIndex];
        EntityRuntimeData currentStats = mecha.GetCalculatedStats();
        EntityRuntimeData simulatedStats = mecha.GetSimulatedStats(currentPartType, focusedItem);

        itemInfoPopup.ShowOrRefresh(currentStats, simulatedStats, focusedItem, currentPartType);
    }

    private void HandleItemClicked(int itemIndex)
    {
        if (mecha == null || itemIndex < 0 || itemIndex >= currentFilteredItems.Count) return;

        ScriptableObject selectedData = currentFilteredItems[itemIndex];

        mecha.EquipPart(currentPartType, selectedData);

        if (itemInfoPopup != null) itemInfoPopup.Hide();
        if (itemCarouselSwipeHint != null) itemCarouselSwipeHint.Hide();

        if (itemCarousel != null)
        {
            itemCarousel.ClearCarousel();
            itemCarousel.gameObject.SetActive(false);
        }

        SetBodyPartUIVisible(true);
        currentStep = GarageStep.BodyPartSelection;
        UpdateInfoButtonVisibility();
        FadeOverlayTo(0f);

        mecha.DisplayCalculatedStats();
    }

    public void GoBack()
    {
        switch (currentStep)
        {
            case GarageStep.SkillSelection:
                if (skillEquipMenu != null) skillEquipMenu.Hide();
                SetBodyPartUIVisible(true);
                currentStep = GarageStep.BodyPartSelection;
                UpdateInfoButtonVisibility();
                break;

            case GarageStep.ItemSelection:
                OpenSetCarousel();
                break;

            case GarageStep.SetSelection:
                if (setInfoPopup != null) setInfoPopup.Hide();
                if (setCarouselSwipeHint != null) setCarouselSwipeHint.Hide();
                if (setCarousel != null)
                {
                    setCarousel.ClearCarousel();
                    setCarousel.gameObject.SetActive(false);
                }
                SetBodyPartUIVisible(true);
                currentStep = GarageStep.BodyPartSelection;
                UpdateInfoButtonVisibility();
                FadeOverlayTo(0f);
                break;

            case GarageStep.BodyPartSelection:
            case GarageStep.MissionSelection:
            case GarageStep.GachaMenu:
                ReturnToMainMenu();
                break;
        }
    }

    private bool ShouldShowInfoButton() => currentStep == GarageStep.BodyPartSelection;

    private void UpdateInfoButtonVisibility()
    {
        bool show = ShouldShowInfoButton();
        SlideInfoButton(show);

        if (paletteMenu != null)
            paletteMenu.SetMenuVisible(show);
    }

    private void HandlePaletteSelected(ColorPaletteData selectedPalette)
    {
        if (mecha != null)
            mecha.ApplyColorPalette(selectedPalette);
    }

    private void HandleOtherMenuButtonClicked()
    {
        if (paletteMenu != null)
            paletteMenu.Collapse();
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
            float t = fadeDuration > 0f ? Mathf.Clamp01(timeElapsed / fadeDuration) : 1f;
            SetOverlayAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));
            yield return null;
        }

        SetOverlayAlpha(targetAlpha);
        fadeCoroutine = null;
    }

    public void LoadTorso() => SelectBodyPart(MechaPartType.Torse);
    public void LoadHead() => SelectBodyPart(MechaPartType.Tete);
    public void LoadLeftArm() => SelectBodyPart(MechaPartType.BrasGauche);
    public void LoadRightArm() => SelectBodyPart(MechaPartType.BrasDroit);
    public void LoadLeftLeg() => SelectBodyPart(MechaPartType.JambeGauche);
    public void LoadRightLeg() => SelectBodyPart(MechaPartType.JambeDroite);
}