using UnityEngine;

public class Axeman : Character
{
    private float scaleDamageAttack_2 = 0.8f, scaleDamageAttack_3 = 2.5f;
    [SerializeField] private SpriteRenderer damageArea;
    [SerializeField] private GameObject stunEffect;
    [SerializeField] private int CountAttack_1, CountAttack_2;
    [SerializeField] private AudioClip Sound_Ulti;
    private float timeStun = 1.5f;
    private bool isHeal = false;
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
            enemy.Hurt(1.5f, () => ApplyStun(enemy, timeStun, stunEffect));

            SimpleAudio.Instance.PlaySFX(Sound_Ulti);
        });

        if (isHeal) this.OnTakeHealth(HP * .05f);
        CameraController.Instance.ShakeCamera();
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);

        this.timeStun *= 2f; isHeal = true;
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
