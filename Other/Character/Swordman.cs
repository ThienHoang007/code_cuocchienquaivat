using UnityEngine;

public class Swordman : Character
{
    [Space(10)]
    [SerializeField] private SpriteRenderer damageArea;
    private float scaleDamageAttack_2 = 1.2f, scaleDamageAttack_3 = 1.5f;
    [SerializeField] private int CountAttack_1, CountAttack_2;
    [SerializeField] private AudioClip Sound_Ulti;
    private float scaleStatsSwordsman = 1;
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

        OnAttackArea(Attack * scaleDamageAttack_3 * scaleStatsSwordsman, damageArea, (e) =>
        {
            e.Hurt(4f);
        });
        OnTakeHealth(Attack * 1.2f * scaleStatsSwordsman);
        DamageTextManager.Show(this.transform.position, (int)Attack, Vector3.zero, DamageText.DamageType.Heal);
    }
    public void PlaySoundUlti()
    {
        SimpleAudio.Instance.PlaySFX(Sound_Ulti);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        scaleStatsSwordsman = 2;
    }
}
