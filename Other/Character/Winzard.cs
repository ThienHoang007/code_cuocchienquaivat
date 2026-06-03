using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

public class Winzard : Character
{
    [SerializeField] private GameObject fronzen_Perfab;
    private Action actionAttack = null;
    private float timeFronzen = 1.5f;

    protected override void Awake()
    {
        base.Awake();
        actionAttack = OnAttack_Type1;
    }

    public override void Atack(Enemy targetEnemy)
    {
        Attack_1();
        this.targetEnemy = targetEnemy;
    }
    public void OnAttack()
    {
        actionAttack?.Invoke();
        SimpleAudio.Instance.PlaySFX(Sound_Attack);
    }
    private void OnAttack_Type1()
    {
        foreach (var e in FindClosestEnemies(this.transform.position, 1))
        {
            ApplyEfffectFronzen(e);
        }
    }
    private void OnAttack_Type2()
    {
        foreach (var e in FindClosestEnemies(this.transform.position, 2))
        {
            ApplyEfffectFronzen(e);
        }
    }
    private void OnAttack_Type3()
    {
        foreach (var e in FindClosestEnemies(this.transform.position, 3))
        {
            ApplyEfffectFronzen(e);
        }
    }
    private List<Enemy> FindClosestEnemies(Vector2 fromPosition, int count)
    {
        return CharacterManager.Instance.enemies
            .Where(enemy => enemy != null && enemy.currentState != CharacterState.Die)   // lọc enemy còn sống
            .OrderBy(enemy => Vector2.Distance(fromPosition, enemy.transform.position))  // sắp xếp theo khoảng cách
            .Take(count)                                                                // lấy N gần nhất
            .ToList();
    }
    private void ApplyEfffectFronzen(Enemy e)
    {
        ApplyFrozen(e, timeFronzen);
    }
    protected override void Event_Star2()
    {
        timeFronzen = 2f;
        this.timeAttackBase -= 1f;

        actionAttack = OnAttack_Type2;
    }

    protected override void Event_Star3()
    {
        timeFronzen = 2.5f;
        this.timeAttackBase -= 2f;

        actionAttack = OnAttack_Type3;
    }
    public void ApplyFrozen(Enemy enemy, float frozenDuration)
    {
        GameUtils.GetFromPool(fronzen_Perfab, GameManager.Instance.fronzenWizard, enemy.transform.position, Quaternion.identity);

        EffectData frozenEffect = new EffectData
        {
            type = EffectType.Frozen,
            duration = frozenDuration,

            onStart = () =>
            {
                enemy.aminEnemy.speed = 0;
                enemy.CanActive = false;
            },

            onEnd = () =>
            {
                enemy.aminEnemy.speed = 1;
                enemy.CanActive = true;
            }
        };

        enemy.ApplyEffect(frozenEffect);
    }

}
