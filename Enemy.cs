using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using DG.Tweening;
using System;
using TMPro;

public abstract class Enemy : MonoBehaviour,IInitializable
{
    public Canvas canvas;
    public Animator aminEnemy;
    public Animator aminEnemyShadow;
    public Transform transformParent;
    public Transform transformParentBack;
    public GameObject perfab_EffectDie;
    public Transform stunParent;
    public Character target;
    public CharacterState currentState { get; private set; }
    [HideInInspector] public bool CanActive = true;
    [HideInInspector] public bool CanInstantiate = false;

    [Space(10)]
    public int id;

    protected List<StatBonus> listStatBonus = new();
    [SerializeField] protected Stats stats = new Stats(1,1,1);
    [SerializeField] protected float timeAttack;

    // Stats
    private ScaleStats scaleStats = new ScaleStats(1,1,1);
    private float cachedAttack;
    private float cachedHP;
    private float cachedDefense;
    public float MoveSpeed;

    private bool needRecalculate = true;

    // Property chỉ đọc cache
    public float Attack { get { RecalculateIfNeeded(); return cachedAttack + UnityEngine.Random.Range(-5, 5); } }
    public float HP { get { RecalculateIfNeeded(); return cachedHP; } }
    public float Defense { get { RecalculateIfNeeded(); return cachedDefense; } }
    public float TimeAttack { get { return timeAttack; } }

    public float HPCurrent { get; private set; }
    protected bool isAttack = true;
    [HideInInspector] public bool CanMove = true;

    [Space(10)]
    public float distanceAttack = 0.01f;
    private const float timeSetActiveFalse = 1.25f;

    [Space(10)]
    [SerializeField] private Slider mainSlider;
    [SerializeField] private Slider ghostSlider;
    [SerializeField] private TextMeshProUGUI textHP;
    private float lerpSpeed = 5f;

    // -- seeting animaition
    public float knockbackDistance = 0.3f;  // khoảng nẩy lùi
    public float knockbackDuration = 0.25f; // thời gian nẩy
    public float knockbackHeight = 0.15f;
    public bool isKnockBack = true;

    [HideInInspector] public Action eventHurt = null;
    private const string Speed = "SpeedHurt";

    private Coroutine ghostCoroutine;

    //effect
    private List<EffectData> activeEffects = new();
    void Awake()
    {
        if (aminEnemy == null)
        {
            aminEnemy = this.GetComponent<Animator>();
        }
        if (canvas.worldCamera == null)
        {
            canvas.worldCamera = Camera.main;
        }
        SetStatsScaleEnemy(GameManager.Instance.scaleStatsEnemy);
        Init();
    }
    void Start()
    {
        SetMaxHealth(HP);
    }
    public void Init()
    {
        this.HPCurrent = HP;
        this.currentState = CharacterState.Idel;

        Idle(); this.CanInstantiate = false; this.CanActive = true;
    }
    public void InitAlive()
    {
        this.target = null;
        this.HPCurrent = HP;
        this.currentState = CharacterState.Idel;
        this.transform.localScale = new Vector3(MathF.Abs(this.transform.localScale.x) * -1, this.transform.localScale.y, this.transform.localScale.z);

        Idle(); ClearAllEffects();

        listStatBonus.Clear(); needRecalculate = true; SetMaxHealth(HP);

        this.CanActive = true; this.CanMove = true; this.isAttack = true;
    }
    public void SetStatsScaleEnemy(ScaleStats scaleStats)
    {
        this.scaleStats = scaleStats;
        needRecalculate = true;
    }
    #region  Effect
    public void ApplyEffect(EffectData newEffect)
    {
        int index = activeEffects.FindIndex(e => e.type == newEffect.type);

        if (index >= 0)
        {
            // Reset duration
            var existing = activeEffects[index];
            existing.duration = newEffect.duration;
            activeEffects[index] = existing;
        }
        else
        {
            // Effect mới → gọi onStart & add
            newEffect.onStart?.Invoke();
            activeEffects.Add(newEffect);
        }
    }

    public void UpdateEffect()
    {
        if (activeEffects.Count == 0) return;

        float delta = Time.deltaTime;
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            var e = activeEffects[i];
            e.duration -= delta;

            e.onUpdate?.Invoke();

            if (e.duration <= 0)
            {
                e.onEnd?.Invoke();
                activeEffects.RemoveAt(i);
            }
            else
            {
                activeEffects[i] = e;
            }
        }
    }

    public void ClearAllEffects()
    {
        foreach (var e in activeEffects)
            e.onEnd?.Invoke();

        activeEffects.Clear();
    }
    #endregion
    public void Idle() => UpdateAnimation(CharacterState.Idel);
    public void Move(Vector3 diriction)
    {
        this.transform.position += diriction * MoveSpeed * Time.deltaTime;
        UpdateAnimation(CharacterState.Run);
        this.isAttack = true;
    }
    public abstract void Atack(Character character);
    public void Hurt(float speed, Action action = null)
    {
        UpdateAnimation(CharacterState.Hurt);
        aminEnemy.SetFloat(Speed, speed);

        if (action == null)
        {
            this.CanActive = false;
            eventHurt = () =>
            {
                Idle();
                this.CanActive = true;
                this.isAttack = true;
            };
        }
        else
        {
            eventHurt = action;
            eventHurt += () => this.isAttack = true;
        }
    }
    public void OnAnimationHurtEnd()
    {
        eventHurt?.Invoke(); eventHurt = null;
    }
    public void OnTakeDamage(float damage, TypeDamage typeDamage = TypeDamage.Physical, Character character = null)
    {
        if (currentState == CharacterState.Die)
        {
            return;
        }

        if (typeDamage == TypeDamage.Physical)
        {
            HPCurrent -= GameUtils.CalculateDamage(damage, this.Defense);
        }
        else
        {
            HPCurrent -= GameUtils.CalculateDamage(damage, 0); // amor is zero
        }
        SetHealth(HPCurrent); // update ui for enemy
        if(textHP) textHP.text = ((int)this.HPCurrent).ToString();
        if (HPCurrent <= 0)
        {
            this.CanInstantiate = true;
       
            OnDie();
            RewardStoneSpawner.Instance.SpawnRewards(this.transform.position);
            RewardStoneSpawner.Instance.SpawnGoldMerga(this.transform.position, 1);
            
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_CollectCoin);
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.GetAudioClipDie());
        }
    }
    public void OnDie()
    {
        UpdateAnimation(CharacterState.Die); CanActive = false;
        if (ghostCoroutine != null)
        {
            ghostSlider.value = ghostSlider.minValue;
            StopCoroutine(ghostCoroutine);
        }
        CameraController.Instance.ShakeCamera();
        Knockback();

        if (aminEnemy.speed == 0) aminEnemy.speed = 1; // reset lai amin cua enemy
    }
    private void Knockback()
    {
        if (!isKnockBack) return;

        Vector3 dir = this.transform.right;
        Vector3 targetPos = transform.position + dir * knockbackDistance;

        Sequence seq = DOTween.Sequence();

        // Di chuyển theo X/Z (top-down)
        seq.Join(transform.DOMoveX(targetPos.x, knockbackDuration).SetEase(Ease.OutQuad));
        seq.Join(transform.DOMoveY(transform.position.y + knockbackHeight, knockbackDuration * 0.5f)
                          .SetEase(Ease.OutQuad) // đi lên
                          .SetLoops(2, LoopType.Yoyo)); // rồi hạ xuống

        seq.OnComplete(() =>
        {
            ShowEffectDead();
            if (this.gameObject.activeInHierarchy) StartCoroutine(Event_DieEnd());
            else Debug.LogError("game object active is false " + this.gameObject.name);
        });
    }
    //public void Event_AnimationDieEnd() => StartCoroutine(Event_DieEnd());
    private void ShowEffectDead()
    {
        GameUtils.GetFromPool(perfab_EffectDie,
            GameManager.Instance.effetcEnemyDead,
            this.transform.position - new Vector3(0, 0.05f, 0),
            Quaternion.identity,
            (g) =>
            {
                var t = g.transform;
                t.DOKill(); // dừng tween cũ nếu có

                Vector3 startLocalPos = t.localPosition;
                Tween currentEffectTween = t.DOLocalMoveY(startLocalPos.y + 1f, 1f)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Incremental)
                    .OnKill(() =>
                    {
                        t.localPosition = startLocalPos;
                    });

                g.GetComponent<Event_AnimationGameObject>().tweenEffect = currentEffectTween;
            });
    }

    public IEnumerator Event_DieEnd()
    {
        yield return new WaitForSeconds(timeSetActiveFalse);

        this.gameObject.SetActive(false);
    }

    public void UpdateAnimation(CharacterState state)
    {
        if (state == currentState || currentState == CharacterState.Die) return;
        currentState = state;

        // Tắt hết các bool trong enum
        foreach (CharacterState s in System.Enum.GetValues(typeof(CharacterState)))
        {
            aminEnemy.SetBool(s.ToString(), false);
            if (aminEnemyShadow) aminEnemyShadow.SetBool(s.ToString(), false);
        }
        aminEnemy.SetBool(state.ToString(), true);
        if (aminEnemyShadow) aminEnemyShadow.SetBool(state.ToString(), true);
    }
    #region UI
    public void SetMaxHealth(float max)
    {
        mainSlider.maxValue = max;
        ghostSlider.maxValue = max;
        mainSlider.value = max;
        ghostSlider.value = max;

        if (textHP) textHP.text = max.ToString();
    }

    public void SetHealth(float current)
    {
        mainSlider.value = current;

        if (ghostCoroutine != null)
            StopCoroutine(ghostCoroutine);

        if (gameObject.activeInHierarchy) ghostCoroutine = StartCoroutine(LerpGhost(current));
    }

    private IEnumerator LerpGhost(float target)
    {
        yield return new WaitForSeconds(0.1f); // Delay nhẹ nếu cần

        while (Mathf.Abs(ghostSlider.value - target) > 0.01f)
        {
            ghostSlider.value = Mathf.Lerp(ghostSlider.value, target, Time.deltaTime * lerpSpeed);
            yield return null;
        }

        ghostSlider.value = target; // Đảm bảo chính xác cuối cùng
    }
    #endregion
    #region stats
    public void ResetStatsEnemy()
    {
        listStatBonus.Clear();
        needRecalculate = true;
    }
    public void RemoveStatBonusEnemy(StatBonus stats)
    {
        listStatBonus.Remove(stats);
        needRecalculate = true;
    }
    public void AddStatBonusEnemy(StatBonus stats)
    {
        listStatBonus.Add(stats);
        needRecalculate = true;
    }
    private void RecalculateIfNeeded()
    {
        if (!needRecalculate) return;

        int attackBonus = 0, hpBonus = 0, defenseBonus = 0;

        foreach (var item in listStatBonus)
        {
            attackBonus += item.AttackModifier;
            hpBonus += item.HPModifier;
            defenseBonus += item.DefenseModifier;
        }

        cachedAttack = stats.baseAttack * this.scaleStats.damage + attackBonus;
        cachedHP = stats.baseHP * this.scaleStats.hp + hpBonus;
        cachedDefense = stats.baseDefense * this.scaleStats.defense + defenseBonus;

        needRecalculate = false;
    }
    #endregion
}
public class StatBonus
{
    public int AttackModifier { get; private set; }
    public int HPModifier { get; private set; }
    public int DefenseModifier { get; private set; }
    public float TimeAttackModifier { get; private set; }

    public StatBonus(int AttackModifier, int HPModifier, int DefenseModifier, float TimeAttackModifier)
    {
        this.AttackModifier = AttackModifier;
        this.HPModifier = HPModifier;
        this.DefenseModifier = DefenseModifier;
        this.TimeAttackModifier = TimeAttackModifier;
    }
}
public enum EffectType { Stun, Slow, Frozen, AttackDown, TimeAttackDown, Burn }

[Serializable]
public struct EffectData
{
    public EffectType type;
    public float duration;
    public Action onStart;
    public Action onUpdate;
    public Action onEnd;
}
[Serializable]
public class ScaleStats
{
    public float damage;
    public float defense;
    public float hp;

    public ScaleStats(float damage = 1, float defense = 1, float hp = 1)
    {
        this.damage = damage;
        this.defense = defense;
        this.hp = hp;
    }
}

