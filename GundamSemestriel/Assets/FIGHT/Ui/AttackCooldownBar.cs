using UnityEngine;
using UnityEngine.UI;

public class AttackCooldownBar : MonoBehaviour
{
    [SerializeField] private Image back;
    [SerializeField] private Image cooldownBar;

    [SerializeField] private FightManager fightManager;
    [SerializeField] private bool isEnemy;
    [SerializeField] private MechaTestProto mecha;
    [SerializeField] private EnemyTouchZone enemy;

    [SerializeField] private Color backColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] private Color barColor = Color.yellow;

    [SerializeField] private float refillDuration = 0.1f;
    [SerializeField] private bool hideOnDeath = false;

    private FightEntity _entity;
    private FightManager _subscribedFightManager;

    private float _cooldownDuration;
    private float _elapsed;
    private float _effectiveRefillDuration;
    private bool _isRunning;

    private void OnValidate()
    {
        InitColors();
    }

    private void Awake()
    {
        if (isEnemy && enemy == null)
            enemy = GetComponentInParent<EnemyTouchZone>();

        FightManager.OnFMReady += LinkEntity;
        if (isEnemy)
            FightManager.OnWaveChanged += HandleWaveChanged;
    }

    private void Start()
    {
        InitColors();
        if (_entity == null && cooldownBar != null)
            cooldownBar.fillAmount = 1f;
    }

    private void Update()
    {
        if (!_isRunning || _entity == null || fightManager == null || cooldownBar == null)
            return;

        if (!fightManager.IsBattleActive || _entity.IsDead)
        {
            _isRunning = false;
            cooldownBar.fillAmount = _entity.IsDead ? 0f : 1f;
            return;
        }

        _elapsed += Time.deltaTime;

        if (_effectiveRefillDuration > 0f && _elapsed < _effectiveRefillDuration)
        {
            cooldownBar.fillAmount = _elapsed / _effectiveRefillDuration;
        }
        else
        {
            float drainDuration = Mathf.Max(0.0001f, _cooldownDuration - _effectiveRefillDuration);
            float drainProgress = Mathf.Clamp01((_elapsed - _effectiveRefillDuration) / drainDuration);
            cooldownBar.fillAmount = 1f - drainProgress;

            if (_elapsed >= _cooldownDuration)
                _isRunning = false;
        }
    }

    private void HandleWaveChanged(int waveNumber)
    {
        LinkEntity();
    }

    private void LinkEntity()
    {
        if (_entity != null)
            _entity.OnDeath -= HandleDeath;

        if (_subscribedFightManager != null)
            _subscribedFightManager.OnAttackCooldownStarted -= HandleAttackCooldownStarted;

        if (fightManager == null && enemy != null)
            fightManager = enemy.fightManager;

        if (fightManager == null)
        {
            return;
        }

        _subscribedFightManager = fightManager;
        _subscribedFightManager.OnAttackCooldownStarted += HandleAttackCooldownStarted;

        if (isEnemy)
        {
            if (enemy != null && enemy.enemySlotIndex >= 0 && enemy.enemySlotIndex < fightManager.EnemyTeam.Length)
                _entity = fightManager.EnemyTeam[enemy.enemySlotIndex];
            else
                _entity = null;
        }
        else
        {
            _entity = fightManager.GetPlayerEntity(mecha);
        }

        _isRunning = false;

        if (_entity == null)
        {
            SetBarVisible(false);
            return;
        }

        SetBarVisible(true);
        _entity.OnDeath += HandleDeath;

        if (cooldownBar != null)
            cooldownBar.fillAmount = 1f;
    }

    private void HandleAttackCooldownStarted(FightEntity entity, float duration)
    {
        if (entity != _entity || duration <= 0f)
            return;

        bool shouldRefill = refillDuration > 0f && cooldownBar != null && cooldownBar.fillAmount < 0.99f;

        _cooldownDuration = duration;
        _elapsed = 0f;
        _effectiveRefillDuration = shouldRefill ? Mathf.Min(refillDuration, duration * 0.25f) : 0f;
        _isRunning = true;

        if (!shouldRefill && cooldownBar != null)
            cooldownBar.fillAmount = 1f;
    }

    private void HandleDeath(FightEntity deadEntity)
    {
        _isRunning = false;

        if (cooldownBar != null)
            cooldownBar.fillAmount = 0f;

        if (hideOnDeath)
            SetBarVisible(false);
    }

    private void SetBarVisible(bool visible)
    {
        if (back != null) back.enabled = visible;
        if (cooldownBar != null) cooldownBar.enabled = visible;
    }

    private void InitColors()
    {
        if (back != null) back.color = backColor;
        if (cooldownBar != null) cooldownBar.color = barColor;
    }

    private void OnDestroy()
    {
        FightManager.OnFMReady -= LinkEntity;
        FightManager.OnWaveChanged -= HandleWaveChanged;

        if (_entity != null)
            _entity.OnDeath -= HandleDeath;

        if (_subscribedFightManager != null)
            _subscribedFightManager.OnAttackCooldownStarted -= HandleAttackCooldownStarted;
    }
}