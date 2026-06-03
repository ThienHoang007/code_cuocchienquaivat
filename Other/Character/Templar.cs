using UnityEngine;

public class Templar : Character
{
    private float scaleDamageAttack_2 = 1.2f, scaleDamageAttack_3 = 2f;
    [SerializeField] private int CountAttack_1, CountAttack_2;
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

        typeDamage = TypeDamage.True;
        OnAttack(scaleDamageAttack_3 * Attack);
        typeDamage = TypeDamage.Physical;
        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        typeDamage = TypeDamage.True;
    }
}
