//ETHAN
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class LifeBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image back;
    [SerializeField] private Image lifeBar;
    [SerializeField] private Image damageBar;
    [SerializeField] private DamagesVisualizer damagesVisualizer;
    
    [SerializeField] private FightManager fightManager;
    [SerializeField] private bool isEnemy;
    [SerializeField] private MechaTestProto mecha;
    [SerializeField] private EnemyTouchZone enemy;

    [Header("Colors")]
    [SerializeField] private Color backColor;
    [SerializeField] private Color lifeBarColor;
    [SerializeField] private Color damagesBarColor;

    [Header("Parameters")]
    [SerializeField] private float damagesLifeAnimTime = 0.5f;
    [SerializeField] private float damagesLifeAnimDelay = 0.5f;

    private FightEntity _entity;
    private float _maxLife;

    private void OnValidate()
    {
        InitColors();
    }

    private void Awake()
    {
        if (isEnemy && enemy == null) enemy = GetComponentInParent<EnemyTouchZone>();
        if (damagesVisualizer == null) damagesVisualizer = GetComponentInChildren<DamagesVisualizer>();
        
        FightManager.OnFMReady += LinkEntity;
        if (isEnemy)
            FightManager.OnWaveChanged += HandleWaveChanged;
    }

    private void Start()
    {
        InitColors();
        if (_entity == null)
        {
            lifeBar.fillAmount = 1f;
            damageBar.fillAmount = 1f;
        }
    }

    private void HandleWaveChanged(int waveNumber)
    {
        LinkEntity();
    }

    private void LinkEntity()
    {
        if (_entity != null)
            _entity.OnDamaged -= HandleDamaged;

        damageBar.DOKill();
        
        if (fightManager == null && enemy != null) fightManager = enemy.fightManager;
        if (fightManager == null)
        {
            Debug.LogWarning("[LifeBar] no fight manager", this);
            return;
        } 
        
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

        if (_entity == null)
        {
            SetBarVisible(false);
            return;
        }

        SetBarVisible(true);
        _maxLife = Mathf.Max(1f, _entity.BaseStats.Hp);
        _entity.OnDamaged += HandleDamaged;

        float ratio = _entity.CurrentHp / _maxLife;
        lifeBar.fillAmount = ratio;
        damageBar.fillAmount = ratio;
    }

    private void SetBarVisible(bool visible)
    {
        if (back != null) back.enabled = visible;
        if (lifeBar != null) lifeBar.enabled = visible;
        if (damageBar != null) damageBar.enabled = visible;
    }

    private void OnDestroy()
    {
        FightManager.OnFMReady -= LinkEntity;
        FightManager.OnWaveChanged -= HandleWaveChanged;

        if (_entity != null)
            _entity.OnDamaged -= HandleDamaged;

        damageBar.DOKill();
    }

    private void InitColors()
    {
        if (back != null) back.color = backColor;
        if (lifeBar != null) lifeBar.color = lifeBarColor;
        if (damageBar != null) damageBar.color = damagesBarColor;
    }

    private void HandleDamaged(FightEntity entity, int damage, bool isCrit)
    {
        float ratio = (float)entity.CurrentHp / _maxLife;

        lifeBar.fillAmount = ratio;

        if (damagesVisualizer != null)
            damagesVisualizer.DisplayDamages(damage, isCrit);

        damageBar.DOKill();
        damageBar.DOFillAmount(ratio, damagesLifeAnimTime).SetDelay(damagesLifeAnimDelay);
    }

}