using System;
using System.Collections;
using UnityEngine;
public class EventEnemy : Enemy
{
    [Space(10)]
    private int countAttack_1;
    private int countAttack_2;
    protected Action eventAttack = null;
    private const string TYPE_ATTACK = "TypeAttack";
    private enum NumberAttack { Attack_1, Attack_2, Attack_3 };

    [Space(10), Header("Setting Enemy")]
    [SerializeField] private bool isAttack_1;
    [SerializeField] private bool isAttack_2, isAttack_3;

    [Space(10), Header("Setting Other")]
    [SerializeField] private float scaleDamageAttack_1 = 1;
    [SerializeField] private float scaleDamageAttack_2 = 1;
    [SerializeField] private SpriteRenderer damageArea_1, damageArea_2;

    [Space(10), Header("Setting Enemy Ranged")]
    [SerializeField] private GameObject arrow_Perfab;
    [SerializeField] private Transform firePoint;

    [Space(10), Header("Setting Count Attack With Type Attack")]
    [SerializeField] private int coutnAttackSetting_1;
    [SerializeField] private int countAttackSetting_2;

    [Header("Sound")]
    [SerializeField] private AudioClip Sound_Attack;
    [SerializeField] private AudioClip Sound_AttackArcher;

    [SerializeField] private AudioClip Sound_AttackArea_1;
    [SerializeField] private AudioClip Sound_AttackArea_2;

    [Space(10)]
    [SerializeField] private AudioClip Sound_Move;
    [SerializeField] private AudioClip Sound_Effect;

    private Character targetCharacter;
    public override void Atack(Character character)
    {
        if (character == null || character.currentState == CharacterState.Die) return;

        targetCharacter = character; 

        if (isAttack_1)
        {
            Attack_1(); return;
        }

        if (isAttack_2)
        {
            Attack_2(coutnAttackSetting_1); return;
        }

        if (isAttack_3)
        {
            Attack_3(coutnAttackSetting_1, countAttackSetting_2); return;
        }
    }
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
        aminEnemy.SetInteger(TYPE_ATTACK, (int)numberAttack);

        isAttack = false;
    }
    private void ResetCountAttack()
    {
        countAttack_1 = 0;
        countAttack_2 = 0;
    }
    public void OnPlaySoundMove()
    {
        SimpleAudio.Instance.PlaySFX(this.Sound_Move);
    }
    public void OnPlaySound_Sfx()
    {
        int value = UnityEngine.Random.Range(0, 2);
        if(value == 0)
        {
            SimpleAudio.Instance.PlaySFX(this.Sound_Effect);
        }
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
    public void OnAttack_1()
    {
        if (targetCharacter == null || targetCharacter.currentState == CharacterState.Die) return;

        targetCharacter.OnTakeDamage(Attack);

        DamageTextManager.Show(targetCharacter.transform.position, (int)Attack, this.transform.localScale, DamageText.DamageType.Normal);
        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }
    public void OnAttack_2()
    {
        if (targetCharacter == null || targetCharacter.currentState == CharacterState.Die) return;

        targetCharacter.OnTakeDamage(Attack * 1.2f);

        DamageTextManager.Show(targetCharacter.transform.position, (int)(Attack * 1.2f), this.transform.localScale, DamageText.DamageType.Normal);
        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }
    public void OnAttackArea_1()
    {
        foreach (Character character in CharacterManager.Instance.characters)
        {
            if (character.currentState == CharacterState.Die) continue;

            if (GameUtils.Contains2D(damageArea_1.bounds, character.transform.position))
            {
                character.OnTakeDamage(Attack * scaleDamageAttack_1);
                DamageTextManager.Show(character.transform.position, (int)(Attack * this.scaleDamageAttack_1), this.transform.localScale, DamageText.DamageType.Normal);
                SimpleAudio.Instance.PlaySFX(this.Sound_AttackArea_1);
            }
        }
    }
    public void OnAttackArea_2()
    {
        foreach (Character character in CharacterManager.Instance.characters)
        {
            if (character.currentState == CharacterState.Die) continue;

            if (GameUtils.Contains2D(damageArea_2.bounds, character.transform.position))
            {
                character.OnTakeDamage(Attack * scaleDamageAttack_2);
                DamageTextManager.Show(character.transform.position, (int)(Attack * this.scaleDamageAttack_2), this.transform.localScale, DamageText.DamageType.Normal);
                SimpleAudio.Instance.PlaySFX(this.Sound_AttackArea_2);
            }
        }
    }
    public void OnAttack_EnemyRanged()
    {
        GameUtils.GetFromPool(arrow_Perfab, GameManager.Instance.arrowEnemys, firePoint.position, Quaternion.identity, (g) =>
                {
                    Bullet_ForEnemy bullet = g.GetComponent<Bullet_ForEnemy>();

                    if (bullet != null)
                    {
                        bullet.InitBulletEnemy(this, targetCharacter);
                        SimpleAudio.Instance.PlaySFX(this.Sound_AttackArcher);
                    }
                });
    }
}
