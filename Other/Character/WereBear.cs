using System.Collections;
using UnityEngine;

public class WereBear : Character
{
    private float scaleDamageAttack_2 = 1.5f, scaleDamageAttack_3 = 2f;
    [SerializeField] private SpriteRenderer damageAreaAttack_1, damageAreaAttack_2, damageAreaAttack_3;
    [SerializeField] private int CountAttack_1, CountAttack_2;
    [SerializeField] private GameObject stunEffect;
    [SerializeField] private AudioClip Sound_Ulti;
    [SerializeField] private AudioClip Sound_SubAttack;
    private float timeStun = 1.5f;
    private bool isStun = false;

    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;

        Attack_3(CountAttack_1, CountAttack_2);
    }
    public void OnAttack_1()
    {
        eventAttack?.Invoke();

        OnAttackArea(Attack, damageAreaAttack_1);
        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
        SimpleAudio.Instance.PlaySFX(this.Sound_SubAttack);
    }
    public void OnAttack_2()
    {
        eventAttack?.Invoke();

        OnAttackArea(Attack * scaleDamageAttack_2, damageAreaAttack_2);
        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
        SimpleAudio.Instance.PlaySFX(this.Sound_SubAttack);
    }
    public void OnAttack_3()
    {
        eventAttack?.Invoke();

        if (isStun)
        {
            OnAttackArea(Attack * scaleDamageAttack_3, damageAreaAttack_3, (e) =>
            {
                e.OnTakeDamage((e.HP - e.HPCurrent) * .05f, TypeDamage.Physical);
                e.Hurt(1.5f, () => ApplyStun(e, timeStun, stunEffect));
            });
        }
        else
        {
            OnAttackArea(Attack * scaleDamageAttack_3, damageAreaAttack_3, (e) =>
            {
                e.OnTakeDamage((e.HP - e.HPCurrent) * .05f, TypeDamage.Physical);
            });
        }

        CameraController.Instance.ShakeCamera();
        SimpleAudio.Instance.PlaySFX(Sound_Ulti);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }

    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        isStun = true;
    }
    public void ApplyStun(Enemy enemy, float stunDuration, GameObject stunPrefab)
    {
        GameObject stun = null;
        EffectData stunEffect = new EffectData
        {
            type = EffectType.Stun,
            duration = stunDuration,
            onStart = () =>
            {
                enemy.aminEnemy.speed = 0;
                enemy.CanActive = false;

                stun = Instantiate(stunPrefab, enemy.stunParent.transform);
                stun.transform.localPosition = Vector3.zero;
            },
            onUpdate = () =>
            {
                // nếu muốn update gì mỗi frame
            },
            onEnd = () =>
            {
                enemy.aminEnemy.speed = 1;
                enemy.CanActive = true;
                enemy.Idle();
                Destroy(stun);
            }
        };

        enemy.ApplyEffect(stunEffect);
    }
}
