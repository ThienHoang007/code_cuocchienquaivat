using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using DG.Tweening;

public enum CharacterState{ 
    Idel, Run, Attack, Hurt, Die
}
public enum TypeDamage{
    Physical, True, Arrow
} 
public abstract class Character : MonoBehaviour, IInitializable
{
    [SerializeField] private Animator aminCharacter;
    [HideInInspector] public CharacterState currentState = CharacterState.Idel;
    public Transform transformParent;
    public Transform transformParentBack;
    public Transform posTable;

    public CharacterStatsTable DataCharacter;
    protected Stats stats = null;

    //Merga
    [SerializeField] private Transform star_Layout;
    public int countStarCurrent { get; private set; }

    // Item
    [SerializeField] private Transform item_Layout;
    [HideInInspector] public List<KeyValuePair<DataItem, GameObject>> equippedItems{ get; private set; } = new List<KeyValuePair<DataItem, GameObject>>(); // danh sách item trên người character

    // Slider
    [SerializeField] private Slider sliderHP, sliderHPGhost;
    private Coroutine ghostCoroutine;
    private float lerpSpeed = 5f;

    //Attack
    [HideInInspector] public Enemy target; // check enemy
    protected Enemy targetEnemy;
    protected bool isAttack = true;
    private int countAttack_1;
    private int countAttack_2;
    protected Action eventAttack = null;
    private const string TYPE_ATTACK = "TypeAttack";
    private enum NumberAttack { Attack_1, Attack_2, Attack_3 };

    // Cache
    protected float scale_Star2 = .25f, scale_Star3 = .25f;

    private float cachedAttack;
    private float cachedHP;
    private float cachedDefense;
    private float cachedTimeAttack;

    // % nhân (multiplicative): mỗi nguồn nhân riêng (1 + p1) * (1 + p2) * ...
    private readonly Dictionary<TypeBuffStat, float> atkPctMult = new();
    private readonly Dictionary<TypeBuffStat, float> hpPctMult  = new();
    private readonly Dictionary<TypeBuffStat, float> defPctMult = new();
    public enum TypeBuffStat{Item, Card, Star};

    private bool needRecalculate = true;

    // Property chỉ đọc cache
    public float Attack { get { RecalculateIfNeeded(); return cachedAttack + UnityEngine.Random.Range(-5, 5); } }
    public float HP { get { RecalculateIfNeeded(); return cachedHP; } }
    public float Defense { get { RecalculateIfNeeded(); return cachedDefense; } }
    public float TimeAttack { get { RecalculateIfNeeded(); return cachedTimeAttack; } }

    public float HPCurrent { get; private set; }
    private Coroutine healCoroutine;

    [Header("Sound")]
    [SerializeField] protected AudioClip Sound_Attack;

    // Property
    [Space(10)] 
    [SerializeField] protected float MoveSpeed = 1f;
    [SerializeField] protected float timeAttackBase;
    [HideInInspector] public float takeHeal = 0;
    [HideInInspector] public float reducaDamage = 0;
    public float distanceAttack = .1f;
    [HideInInspector] public bool CanMove = true;
    protected TypeDamage typeDamage = TypeDamage.Physical;

    [SerializeField] private Image icon;

    // ... trong class của bạn
    private Vector3 _iconBaseScale = Vector3.one;
    private Tween _showTween;
    private Tween _pulseTween;
    protected virtual void Awake()
    {
        countStarCurrent = 1; // star 

        this.HPCurrent = this.HP; // hp
        InitSlider(this.HPCurrent);
        InitStats();

        icon.gameObject.SetActive(false);
    }
    public void Init()
    {
        this.currentState = CharacterState.Idel; this.gameObject.SetActive(true);
        Idle();

        this.target = null;
        this.HPCurrent = this.HP; InitSlider(this.HP);
        this.CanMove = true;
        this.isAttack = true;
        this.countAttack_1 = 0;
        this.countAttack_2 = 0;
        this.transform.localScale = new Vector3(MathF.Abs(this.transform.localScale.x), this.transform.localScale.y, this.transform.localScale.z);
    }
    private void InitStats()
    {
        this.AddAttackPercentMult(TypeBuffStat.Card, CardSystemController.Instance.scaleDamageUnit, false);
        this.AddDefensePercentMult(TypeBuffStat.Card, CardSystemController.Instance.scaleDefUnit, false);
        this.AddHPPercentMult(TypeBuffStat.Card, CardSystemController.Instance.scaleHpUnit, false);

        this.takeHeal = CardSystemController.Instance.takeHeal;
        this.reducaDamage = CardSystemController.Instance.reducaDamage;
    }
public void ShowIconCharacter(int id)
{
    // Đổi sprite như bạn đang làm
    if (id == this.DataCharacter.id)
        icon.sprite = GameManager.Instance.iconAdd;
    else
        icon.sprite = GameManager.Instance.iconSwap;

    var rt = icon.rectTransform;

    // Nếu đã hiện + đang loop rồi thì chỉ đảm bảo sprite & thoát (tránh giật)
    if (icon.gameObject.activeSelf && _pulseTween != null && _pulseTween.active && _pulseTween.IsPlaying())
        return;

    // Chuẩn bị trạng thái sạch
    _showTween?.Kill(false);
    _pulseTween?.Kill(false);

    // Bật object và đặt scale về 0 để vào tween "show"
    icon.gameObject.SetActive(true);
    rt.localScale = Vector3.zero;

    // Tween show: 0 -> scale gốc (êm, không overshoot)
    _showTween = rt
        .DOScale(_iconBaseScale, 0.22f)                    // nhanh, gọn
        .SetEase(Ease.OutQuad)
        .SetLink(icon.gameObject, LinkBehaviour.KillOnDisable)
        .OnComplete(() =>
        {
            // Bắt đầu nhịp thở: gốc <-> gốc*1.2 (mượt, không khựng)
            _pulseTween = rt
                .DOScale(_iconBaseScale * 1.2f, 0.8f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(icon.gameObject, LinkBehaviour.KillOnDisable);
        });
}

public void HideIconCharacter()
{
    if (!icon.gameObject.activeSelf)
        return;

    var rt = icon.rectTransform;

    // Dừng pulse trước khi ẩn
    _pulseTween?.Kill(false);
    _pulseTween = null;

    // Nếu đang có showTween thì kill để không tranh chấp
    _showTween?.Kill(false);

    // Tween ẩn: scale về 0 rồi tắt
    _showTween = rt
        .DOScale(Vector3.zero, 0.18f)
        .SetEase(Ease.InQuad)
        .SetLink(icon.gameObject, LinkBehaviour.KillOnDisable)
        .OnComplete(() =>
        {
            icon.gameObject.SetActive(false);
            // Trả scale về gốc để lần sau show lại từ 0 -> gốc đúng chuẩn
            rt.localScale = _iconBaseScale;
        });
}
    #region Controller Attack
    protected void Attack_1()
    {
        if (isAttack) SetAttack(NumberAttack.Attack_1);
    }
    protected void Attack_2(int countAttack_3)
    {
        if (!isAttack) return;

        if (this.countAttack_1 < countAttack_3)
        {
            SetAttack(NumberAttack.Attack_1);
            countAttack_1++;
        }
        else
        {
            SetAttack(NumberAttack.Attack_3);
            ResetCountAttack();
        }
    }
    protected void Attack_3(int countAttack_1, int countAttack_2)
    {
        if (!isAttack) return;

        if (this.countAttack_2 >= countAttack_2)
        {
            SetAttack(NumberAttack.Attack_3);
            ResetCountAttack();
        }
        else if (this.countAttack_1 < countAttack_1)
        {
            SetAttack(NumberAttack.Attack_1);
            this.countAttack_1++;
            this.countAttack_2++;
        }
        else
        {
            SetAttack(NumberAttack.Attack_2);
            this.countAttack_2++;
            this.countAttack_1 = 0;
        }
    }
    private void SetAttack(NumberAttack numberAttack)
    {
        UpdateAnimation(CharacterState.Attack);
        aminCharacter.SetInteger(TYPE_ATTACK, (int)numberAttack);

        isAttack = false;
    }
    private void ResetCountAttack()
    {
        countAttack_1 = 0;
        countAttack_2 = 0;
    }
    public void OnEndAnimationAttack()
    {
        UpdateAnimation(CharacterState.Idel);
        StartCoroutine(SetAttackIsTrueAfterTime(TimeAttack));
    }
    protected IEnumerator SetAttackIsTrueAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        isAttack = true;
    }
    #endregion
    #region Event Attack
    public abstract void Atack(Enemy targetEnemy);
    protected void OnAttack(float Attack)
    {
        if (targetEnemy != null && targetEnemy.currentState != CharacterState.Die)
        {
            targetEnemy.OnTakeDamage(Attack, typeDamage);
            this.OnTakeHealth(Attack * takeHeal);

            DamageTextManager.Show(targetEnemy.transform.position, (int)Attack, this.transform.localScale, DamageText.DamageType.Normal);

            SimpleAudio.Instance.PlaySFX(Sound_Attack);
        }
    }
    protected void OnAttackArea(float Attack, SpriteRenderer damageArea, Action<Enemy> eventEnemy = null)
    {
        foreach (Enemy enemy in CharacterManager.Instance.enemies)
        {
            if (enemy.currentState == CharacterState.Die) continue;
            if (GameUtils.Contains2D(damageArea.bounds, this.transform.localScale.x > 0 ? enemy.transformParent.position : enemy.transformParentBack.position))
            {
                enemy.OnTakeDamage(Attack, typeDamage);
                eventEnemy?.Invoke(enemy);
                DamageTextManager.Show(targetEnemy.transform.position, (int)Attack, this.transform.localScale, DamageText.DamageType.Normal);
            }
        }

        this.OnTakeHealth(Attack * this.takeHeal);
    }
    #endregion
    #region Animation
    public void OnTakeDamage(float damage)
    {
        float damageReduce = damage - damage * reducaDamage;
        HPCurrent -= GameUtils.CalculateDamage(damageReduce, this.Defense);

        UpdateSlider(HPCurrent);

        if (HPCurrent < 0)
        {
            Die();
        }
    }
    /// <summary>
    /// Gọi để hồi máu
    /// </summary>
    /// <param name="healAmount">Lượng máu hồi</param>
    public void OnTakeHealth(float healAmount)
    {
        if (healAmount == 0) return;
        // Nếu đã chết thì không cho heal nữa
        if (HPCurrent <= 0)
            return;

        if (healCoroutine != null)
        {
            StopCoroutine(healCoroutine);
            healCoroutine = null;
        }

        HPCurrent = Mathf.Min(HPCurrent + healAmount, HP);
        sliderHP.value = HPCurrent;
        DamageTextManager.Show(this.transform.position, (int)healAmount, Vector3.zero, DamageText.DamageType.Heal);
    }

    public void Idle() => UpdateAnimation(CharacterState.Idel);
    public void Move(Vector3 direction)
    {
        // Di chuyển như cũ
        this.transform.position += direction * MoveSpeed * Time.deltaTime;

        // Animation chạy
        UpdateAnimation(CharacterState.Run);
        this.isAttack = true;
    }

    private void Die()
    {
        UpdateAnimation(CharacterState.Die);
        UpdateSliderWhenCharacterDie();

        StartCoroutine(SetActiveIsFalseAfterTime(1f));
    }
    private IEnumerator SetActiveIsFalseAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        this.gameObject.SetActive(false);
    }
    protected void UpdateAnimation(CharacterState state)
    {
        if (state == currentState || currentState == CharacterState.Die) return;
        currentState = state;

        foreach (CharacterState s in System.Enum.GetValues(typeof(CharacterState)))
        {
            aminCharacter.SetBool(s.ToString(), false);
        }

        aminCharacter.SetBool(state.ToString(), true);
    }
    #endregion
    #region UISlider
    private void InitSlider(float hp)
    {
        sliderHP.maxValue = hp;
        sliderHPGhost.maxValue = hp;

        sliderHP.value = sliderHP.maxValue;
        sliderHPGhost.value = sliderHPGhost.maxValue;
    }
    private void UpdateSliderWhenCharacterDie()
    {
        if (ghostCoroutine != null)
        {
            sliderHPGhost.value = sliderHPGhost.minValue;
            StopCoroutine(ghostCoroutine);
        }
    }
    private void UpdateSlider(float current)
    {
        sliderHP.value = current;

        if (ghostCoroutine != null)
            StopCoroutine(ghostCoroutine);

        if (gameObject.activeInHierarchy) ghostCoroutine = StartCoroutine(LerpGhost(current));
    }

    private IEnumerator LerpGhost(float target)
    {
        yield return new WaitForSeconds(0.1f); // Delay nhẹ nếu cần

        while (Mathf.Abs(sliderHPGhost.value - target) > 0.01f)
        {
            sliderHPGhost.value = Mathf.Lerp(sliderHPGhost.value, target, Time.deltaTime * lerpSpeed);
            yield return null;
        }

        sliderHPGhost.value = target; // Đảm bảo chính xác cuối cùng
    }
    #endregion
    #region EquipItem

    // Thêm item -> gắn xong thì stats cần cập nhật lại
    public bool EquipItem(DataItem item)
    {
        if (equippedItems.Count < 3)
        {
            needRecalculate = true;

            GameObject obj = Instantiate(GameManager.Instance.item_Perfab, item_Layout);
            obj.GetComponent<Image>().sprite = item.icon;

            equippedItems.Add(new KeyValuePair<DataItem, GameObject>(item, obj));
            return true;
        }

        return false;
    }
    public void UnequipItem(KeyValuePair<DataItem, GameObject> item)
    {
        Destroy(item.Value);
        equippedItems.Remove(item);
        
        needRecalculate = true;
    }
    private Stats GetStatsCharacter(int id)
    {
        foreach (var characterData in GameManager.Instance.playerData.characterDatas)
        {
            if (characterData.id == id)
            {
                return new Stats(characterData.attack, characterData.hp, characterData.defense);
            }
        }
        return new Stats(this.DataCharacter.damageDefaul, this.DataCharacter.hpDefaul, this.DataCharacter.amorDefaul);
    }
    // Tính toán lại chỉ số (chỉ khi cần)
    private void RecalculateIfNeeded()
    {
        if (!needRecalculate) return;
        if (stats == null)
        {
            stats = GetStatsCharacter(DataCharacter.id);
        }

        float TimeAttackBonus = 0;

        atkPctMult[TypeBuffStat.Item] = 0;
        defPctMult[TypeBuffStat.Item] = 0;
        hpPctMult[TypeBuffStat.Item] = 0;

        foreach (var item in equippedItems)
        {
            this.AddAttackPercentMult(TypeBuffStat.Item, item.Key.AttackModifier);
            this.AddDefensePercentMult(TypeBuffStat.Item, item.Key.DefenseModifier);
            this.AddHPPercentMult(TypeBuffStat.Item, item.Key.HPModifier);

            TimeAttackBonus += item.Key.TimeAttackModifier;
        }

        cachedAttack = stats.baseAttack + stats.baseAttack * GetScaleStats(atkPctMult);
        cachedHP = stats.baseHP + stats.baseHP * GetScaleStats(hpPctMult);
        cachedDefense = stats.baseDefense + stats.baseDefense * GetScaleStats(defPctMult);
        cachedTimeAttack = timeAttackBase - Math.Clamp(-TimeAttackBonus, 0, -TimeAttackBonus);

        needRecalculate = false;
    }
    public void AddAttackPercentMult(TypeBuffStat typeBuffStat, float pct, bool isAdd = true)
    {
        if (atkPctMult.ContainsKey(typeBuffStat))
        {
            if (isAdd) atkPctMult[typeBuffStat] += pct;
            else atkPctMult[typeBuffStat] = pct;
        }
        else
        {
            atkPctMult.Add(typeBuffStat, pct);
        }
        
        needRecalculate = true;   
    }
    public void AddHPPercentMult(TypeBuffStat typeBuffStat, float pct, bool isAdd = true)
    {
        if (hpPctMult.ContainsKey(typeBuffStat))
        {
            if (isAdd) hpPctMult[typeBuffStat] += pct;
            else hpPctMult[typeBuffStat] = pct;
        }
        else
        {
            hpPctMult.Add(typeBuffStat, pct);
        }
        
        needRecalculate = true;
    }

    public void AddDefensePercentMult(TypeBuffStat typeBuffStat, float pct, bool isAdd = true)
    {
        if (defPctMult.ContainsKey(typeBuffStat))
        {
            if (isAdd) defPctMult[typeBuffStat] += pct;
            else defPctMult[typeBuffStat] = pct;
        }
        else
        {
            defPctMult.Add(typeBuffStat, pct);
        }

        needRecalculate = true;
    }

    private float GetScaleStats(Dictionary<TypeBuffStat, float> scaleStats)
    {
        if (scaleStats == null || scaleStats.Count == 0) return 0;
        
        float tempScale = 0;
        foreach (var scale in scaleStats)
        {
            tempScale += scale.Value;
        }
        return tempScale;
    }
    protected void ScaleBaseStat(float scale)
    {
        this.AddAttackPercentMult(TypeBuffStat.Star, scale);
        this.AddDefensePercentMult(TypeBuffStat.Star, scale);
        this.AddHPPercentMult(TypeBuffStat.Star, scale);
        
        needRecalculate = true;
    }
    #endregion
    #region Merga
    protected abstract void Event_Star2();
    protected abstract void Event_Star3();

    public bool Merga(CharacterItem characterItemMerga)
    {
        if (characterItemMerga.data.id != this.DataCharacter.id || characterItemMerga.countStarCurrent != this.countStarCurrent
        || this.countStarCurrent == 3 || characterItemMerga.countStarCurrent == 3) return false;

        if(!GoldManager.Instance.SpendGoldMerga(countStarCurrent, this.transform.position)) return false;

        if (countStarCurrent == 1)
        {
            this.Event_Star2();
            this.InstantiateEffect(); this.transform.localScale += new Vector3(.1f, .1f, .1f); this.countStarCurrent = 2;
        }
        else // == 2
        {
            this.Event_Star3();
            this.InstantiateEffect(); this.transform.localScale += new Vector3(.1f, .1f, .1f); this.countStarCurrent = 3;
        }
        return true;
    }
    public void CharacterToStar(int countStart)
    {
        if (countStart == 2)
        {
            this.Event_Star2(); Instantiate(GameManager.Instance.star_Perfab, star_Layout); 
            countStarCurrent = 2;
            this.transform.localScale += new Vector3(.1f, .1f, .1f);
        }
        else if (countStart == 3)
        {
            this.Event_Star2();
            this.Event_Star3(); Instantiate(GameManager.Instance.star_Perfab, star_Layout); Instantiate(GameManager.Instance.star_Perfab, star_Layout);
            countStarCurrent = 3;
            this.transform.localScale += new Vector3(.2f, .2f, .2f);
        }
    }
    public void CharacterLevelUp(int countStart)
    {
        if (countStart == 2)
        {
            this.Event_Star2(); Instantiate(GameManager.Instance.star_Perfab, star_Layout); countStarCurrent = 2; this.transform.localScale += new Vector3(.1f, .1f, .1f);
        }
        else if (countStart == 3)
        {
            this.Event_Star3(); Instantiate(GameManager.Instance.star_Perfab, star_Layout); countStarCurrent = 3; this.transform.localScale += new Vector3(.1f, .1f, .1f);
        }
    }
    public void InstantiateEffect()
    {
        Instantiate(GameManager.Instance.star_Perfab, star_Layout);
        GameUtils.GetFromPool(GameManager.Instance.effectLevelUp, GameManager.Instance.effectLevelUps, this.transform.position, Quaternion.identity, (g) =>
        {
            ParticleSystem p = g.GetComponent<ParticleSystem>();

            p.Clear(true);
            p.Play(true);
        });
    }
    #endregion
}
    [System.Serializable]
    public class Stats
    {
        public float baseAttack;
        public float baseHP;
        public float baseDefense;

        public Stats(float baseAttack, float baseHP, float baseDefense)
        {
            this.baseAttack = baseAttack;
            this.baseHP = baseHP;
            this.baseDefense = baseDefense;
        }
    }
