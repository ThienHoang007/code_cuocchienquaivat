using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class Priest : Character
{
    [SerializeField] private GameObject heal_Perfab;
    [SerializeField] private AudioClip Sound_Heal;
    private Action actionAttack = null;
    private float scaleHeal = .07f;
    protected override void Awake()
    {
        base.Awake();
        actionAttack = Attack_Type1;
    }
    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;
        Attack_1();
    }
    public void OnAttack()
    {
        actionAttack?.Invoke();
        SimpleAudio.Instance.PlaySFX(Sound_Heal);
    }
    private void Attack_Type1()
    {
        foreach (var c in GetWeakest(CharacterManager.Instance.characters, 1))
        {
            c.OnTakeHealth((c.HP - c.HPCurrent) * scaleHeal);
            InstantiateEffectHeal(c.transform);
        }
    }
    private void Attack_Type2()
    {
        foreach (var c in GetWeakest(CharacterManager.Instance.characters, 2))
        {
            c.OnTakeHealth((c.HP - c.HPCurrent) * scaleHeal * 2);
            InstantiateEffectHeal(c.transform);
        }
    }
    private void Attack_Type3()
    {
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c.HPCurrent == c.HP || c == this || c.currentState == CharacterState.Die) continue;

            c.OnTakeHealth((c.HP - c.HPCurrent) * scaleHeal * 2);
            InstantiateEffectHeal(c.transform);
        }
    }
    /// <param name="characters">Danh sách nhân vật</param>
    /// <param name="count">Số lượng nhân vật cần lấy</param>
    /// <param name="useRatio">true: dùng tỉ lệ máu, false: dùng máu hiện tại</param>
    /// <returns>Danh sách nhân vật yếu máu nhất</returns>
    public List<Character> GetWeakest(List<Character> characters, int count, bool useRatio = true)
    {
        if (characters == null || characters.Count == 0)
            return new List<Character>();

        if (useRatio)
        {
            return characters
                .Where(c => c.currentState != CharacterState.Die && c != null && c.gameObject.activeSelf)
                .OrderBy(c => (float)c.HPCurrent / c.HP)
                .Take(count)
                .ToList();
        }
        else
        {
            return characters
                .OrderBy(c => c.HPCurrent)
                .Take(count)
                .ToList();
        }
    }
    private GameObject InstantiateEffectHeal(Transform transform)
    {
        return GameUtils.GetFromPool(heal_Perfab, GameManager.Instance.healPriest, transform.position, Quaternion.identity, null, transform);
    }
    protected override void Event_Star2()
    {
        actionAttack = Attack_Type2;
        this.timeAttackBase -= 0.5f;
    }

    protected override void Event_Star3()
    {
        actionAttack = Attack_Type3;
        this.timeAttackBase -= 1f;
    }
}
