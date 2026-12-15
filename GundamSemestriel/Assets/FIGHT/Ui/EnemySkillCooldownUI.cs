using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemySkillCooldownUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FightManager fightManager;
    [Tooltip("Optionnel : si renseigné, récupère automatiquement fightManager et le slot de l'ennemi.")]
    [SerializeField] private EnemyTouchZone enemyTouchZone;
    [Range(0, 2)]
    [SerializeField] private int enemySlotIndex = 0;

    [Header("UI")]
    [Tooltip("Conteneur enfant à afficher/masquer (ne pas assigner l'objet qui porte ce script).")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image cooldownImage;
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private TMP_Text skillNameText;

    [Header("Options")]
    [Tooltip("False = le cercle se vide de 1 à 0 (comme UltBehaviour). True = le cercle se remplit de 0 à 1.")]
    [SerializeField] private bool invertFill = false;
    [Tooltip("Effet punch au déclenchement du skill (0 pour désactiver).")]
    [SerializeField] private float castPunchScale = 0.15f;
    [SerializeField] private float castPunchDuration = 0.2f;

    private FightEntity _boundEntity;
    private FightManager _subscribedFightManager;
    private float _cooldownDuration;
    private int _lastDisplayedSeconds = -1;
    private Tween _punchTween;

    private void Awake()
    {
        if (enemyTouchZone == null)
            enemyTouchZone = GetComponentInParent<EnemyTouchZone>();

        FightManager.OnFMReady += BindEnemy;
        FightManager.OnWaveChanged += HandleWaveChanged;
    }

    private void Start()
    {
        if (_boundEntity == null)
            BindEnemy();
    }

    [SerializeField] private bool hideSkillNameOnCooldown = true;

    private void UpdateCooldownVisual(float remaining)
    {
        bool isOnCooldown = remaining > 0f;

        if (cooldownImage != null)
        {
            bool showImage = invertFill || isOnCooldown;
            if (cooldownImage.gameObject.activeSelf != showImage)
                cooldownImage.gameObject.SetActive(showImage);

            float ratio = isOnCooldown ? Mathf.Clamp01(remaining / _cooldownDuration) : 0f;
            cooldownImage.fillAmount = invertFill ? (1f - ratio) : ratio;
        }

        if (skillNameText != null && hideSkillNameOnCooldown)
        {
            bool showName = !isOnCooldown;
            if (skillNameText.gameObject.activeSelf != showName)
                skillNameText.gameObject.SetActive(showName);
        }

        if (cooldownText != null)
        {
            if (isOnCooldown)
            {
                int seconds = Mathf.CeilToInt(remaining);
                if (seconds != _lastDisplayedSeconds)
                {
                    _lastDisplayedSeconds = seconds;
                    cooldownText.text = $"{seconds}s";
                }

                if (!cooldownText.gameObject.activeSelf)
                    cooldownText.gameObject.SetActive(true);
            }
            else if (_lastDisplayedSeconds != 0 || cooldownText.gameObject.activeSelf)
            {
                _lastDisplayedSeconds = 0;
                cooldownText.text = string.Empty;
                cooldownText.gameObject.SetActive(false);
            }
        }
    }
    
    
    private void Update()
    {
        if (_boundEntity == null || _boundEntity.IsDead || _cooldownDuration <= 0f)
            return;

        if (fightManager == null || !fightManager.IsBattleActive)
            return;

        UpdateCooldownVisual(_boundEntity.RemainingSkillCooldown);
    }

    private void HandleWaveChanged(int waveNumber)
    {
        BindEnemy();
    }

    private void BindEnemy()
    {
        UnbindEnemy();

        if (fightManager == null && enemyTouchZone != null)
            fightManager = enemyTouchZone.fightManager;

        if (fightManager == null)
        {
            SetVisible(false);
            return;
        }

        int slotIndex = enemyTouchZone != null ? enemyTouchZone.enemySlotIndex : enemySlotIndex;

        if (slotIndex < 0 || slotIndex >= fightManager.EnemyTeam.Length)
        {
            SetVisible(false);
            return;
        }

        _boundEntity = fightManager.EnemyTeam[slotIndex];
        SkillData skill = _boundEntity != null ? _boundEntity.EquippedSkill : null;

        if (_boundEntity == null || _boundEntity.IsDead || skill == null || skill.Cooldown <= 0f)
        {
            _boundEntity = null;
            SetVisible(false);
            return;
        }

        _cooldownDuration = skill.Cooldown;
        _lastDisplayedSeconds = -1;

        _boundEntity.OnDeath += HandleEntityDeath;

        _subscribedFightManager = fightManager;
        _subscribedFightManager.OnSkillTriggered += HandleSkillTriggered;

        UpdateSkillNameUI(skill);
        SetVisible(true);
        UpdateCooldownVisual(_boundEntity.RemainingSkillCooldown);
    }

    private void HandleSkillTriggered(FightEntity caster, SkillData skill)
    {
        if (caster != _boundEntity || castPunchScale <= 0f)
            return;

        Transform target = visualRoot != null ? visualRoot.transform : transform;
        _punchTween?.Complete();
        _punchTween = target.DOPunchScale(Vector3.one * castPunchScale, castPunchDuration, 4, 0.5f);
    }

    private void HandleEntityDeath(FightEntity deadEntity)
    {
        UnbindEnemy();
        SetVisible(false);
    }

    private void UpdateSkillNameUI(SkillData skill)
    {
        if (skillNameText == null)
            return;

        skillNameText.text = string.IsNullOrWhiteSpace(skill.SkillName)
            ? skill.name
            : skill.SkillName;
    }

    private void SetVisible(bool visible)
    {
        if (visualRoot != null && visualRoot != gameObject)
        {
            visualRoot.SetActive(visible);
            return;
        }

        if (backgroundImage != null) backgroundImage.enabled = visible;
        if (cooldownImage != null) cooldownImage.enabled = visible;
        if (cooldownText != null) cooldownText.enabled = visible;
        if (skillNameText != null) skillNameText.enabled = visible;
    }

    private void UnbindEnemy()
    {
        _punchTween?.Complete();
        _punchTween = null;

        if (_boundEntity != null)
        {
            _boundEntity.OnDeath -= HandleEntityDeath;
            _boundEntity = null;
        }

        if (_subscribedFightManager != null)
        {
            _subscribedFightManager.OnSkillTriggered -= HandleSkillTriggered;
            _subscribedFightManager = null;
        }

        _cooldownDuration = 0f;
        _lastDisplayedSeconds = -1;
    }

    private void OnDestroy()
    {
        FightManager.OnFMReady -= BindEnemy;
        FightManager.OnWaveChanged -= HandleWaveChanged;
        UnbindEnemy();
    }
}