using System.Collections;
using UnityEngine;

public class Lancer : Character
{
    private float scaleDamageAttack_2 = .5f, scaleDamageAttack_3 = .7f;
    [SerializeField] private SpriteRenderer damageArea;
    [SerializeField] private int CountAttack_1, CountAttack_2;

    private float timeEffetc = 2f;
    private float scaleEffectAttackDown = .3f, scaleEffectAttackUp = .2f;
    private float scaleEffect = 1;
    private float AttackBonus = 0;
    private float timeAttackLancer = 2;
    private float timeAttackDown = 2;

    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;

        Attack_3(this.CountAttack_1, this.CountAttack_2);
    }

    public void OnAttack_1()
    {
        eventAttack?.Invoke();
        OnAttack(Attack + AttackBonus);
    }
    public void OnAttack_2()
    {
        eventAttack?.Invoke();
        OnAttack(scaleDamageAttack_2 * Attack + AttackBonus);
        ApplyAttackDown(targetEnemy, timeAttackDown, this.scaleEffectAttackDown, this.scaleEffect);

        targetEnemy.Hurt(1.5f);
    }
    public void OnAttack_3()
    {
        eventAttack?.Invoke();
        OnAttackArea(Attack * scaleDamageAttack_3 + AttackBonus, damageArea, (e) =>
        {
            e.Hurt(2);
        });

        if (AttackBonus == 0)
        {
            timeAttackLancer = timeEffetc;
            StartCoroutine(EffectAttackBonus());
        }
        else
        {
            timeAttackLancer = timeEffetc;
        }

        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        this.scaleEffect = 1.5f;
    }
    public void ApplyAttackDown(Enemy enemy, float duration, float scaleEffectAttackDown, float scaleEffect)
    {
        float damageDown = enemy.Attack * scaleEffectAttackDown * scaleEffect;
        StatBonus statBonus = new StatBonus(-(int)damageDown, 0, 0, 0);

        EffectData attackDownEffect = new EffectData
        {
            type = EffectType.AttackDown,
            duration = duration,

            onStart = () =>
            {
                enemy.AddStatBonusEnemy(statBonus);
            },

            onEnd = () =>
            {
                enemy.RemoveStatBonusEnemy(statBonus);
            }
        };

        enemy.ApplyEffect(attackDownEffect);
    }

    private IEnumerator EffectAttackBonus()
    {
        AttackBonus = Attack * scaleEffectAttackUp * scaleEffect;

        while (this.timeAttackLancer > 0)
        {
            this.timeAttackLancer -= Time.deltaTime;
            yield return null;
        }

        AttackBonus = 0;
    }
}
