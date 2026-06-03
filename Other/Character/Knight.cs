using UnityEngine;

public class Knight : Character
{
    [Space(10)]
    [SerializeField] private SpriteRenderer damageArea;
    [SerializeField] private GameObject FireEffetc;
    private float scaleDamageAttack_2 = 1.2f, scaleDamageAttack_3 = 1.5f;
    [SerializeField] private int CountAttack_1, CountAttack_2;
    [SerializeField] private AudioClip Sound_Fire;
    private float scaleDamageBurn = 1;
    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;

        Attack_3(this.CountAttack_1, this.CountAttack_2);
    }

    public void OnAttack_1()
    {
        eventAttack?.Invoke();
        OnAttack(Attack);
    }
    public void OnAttack_2()
    {
        eventAttack?.Invoke();
        OnAttack(scaleDamageAttack_2 * Attack);
    }
    public void OnAttack_3()
    {
        eventAttack?.Invoke();

        OnAttackArea(Attack * scaleDamageAttack_3, damageArea, (enemy) =>
        {
            ApplyBurn(enemy, 2.1f);
        });

        SimpleAudio.Instance.PlaySFX(Sound_Fire);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2); 
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        this.CountAttack_2 = 0;
        this.scaleDamageBurn = 2;
    }
    public void ApplyBurn(Enemy enemy, float burnDuration)
    {
        float tickInterval = 0.5f; // mỗi 0.5s gây damage
        float tickTimer = 0f;

        GameObject eff = null;

        EffectData burnEffect = new EffectData
        {
            type = EffectType.Burn,
            duration = burnDuration,

            onStart = () =>
            {
                eff = Instantiate(FireEffetc, enemy.transform);
                eff.transform.localPosition = Vector3.zero;
            },

            onUpdate = () =>
            {
                tickTimer += Time.deltaTime;

                if (tickTimer >= tickInterval)
                {
                    tickTimer -= tickInterval; // reset timer
                    float damage = Mathf.Clamp(enemy.HP * 0.02f * scaleDamageBurn, enemy.HP * 0.02f * scaleDamageBurn, this.Attack * 1.5f); // 4% máu tối đa
                    enemy.OnTakeDamage(damage, TypeDamage.Physical);
                }
            },

            onEnd = () =>
            {
                Destroy(eff);
            }
        };

        enemy.ApplyEffect(burnEffect);
    }

}
