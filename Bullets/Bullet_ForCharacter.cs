using System;
using UnityEngine;

public class Bullet_ForCharacter : MonoBehaviour
{
    [Space(10)]
    [SerializeField] private GameObject hitEffect;
    [SerializeField] private float speedBullet;
    [SerializeField] private float distanceDestroy;
    [SerializeField] private float hitRadius = 0.15f; // bán kính check va chạm
    [SerializeField] private AudioClip Sound_Hit;

    private Enemy targetEnemy;
    private Character Character;
    private Action<Enemy> event_Colision = null;

    // ✅ Vị trí cuối cùng của enemy
    private Vector3 lastKnownPosition;

    void Update()
    {
        MoveBullet();
        RotationBullet();
        CheckHitByDistance();
        CheckDestroyDistance();
    }

    public void InitBulletCharacter(Enemy enemy, Character character, Action<Enemy> eventColiider = null)
    {
        this.targetEnemy = enemy;
        this.Character = character;

        lastKnownPosition = enemy != null ? enemy.transform.position : transform.position;

        if (eventColiider == null)
        {
            this.event_Colision = (e) =>
            {
                e.OnTakeDamage(character.Attack, TypeDamage.Physical);
                DamageTextManager.Show(e.transform.position, (int)character.Attack, e.transform.localScale * -1);
            };
        }
        else this.event_Colision = eventColiider;
    }

    private void MoveBullet()
    {
        Vector3 targetPos;

        if (targetEnemy != null && targetEnemy.gameObject.activeSelf)
        {
            targetPos = targetEnemy.transform.position;
            lastKnownPosition = targetPos; // luôn update vị trí mới
        }
        else
        {
            targetPos = lastKnownPosition;
        }

        Vector2 dir = (targetPos - this.transform.position).normalized;
        this.transform.position += (Vector3)dir * speedBullet * Time.deltaTime;
    }

    private void RotationBullet()
    {
        Vector2 direction = (lastKnownPosition - this.transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        this.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void CheckHitByDistance()
    {
        float dist = Vector2.Distance(transform.position, lastKnownPosition);

        if (dist <= hitRadius)
        {
            if (targetEnemy != null)
            {
                // Enemy còn sống → gây damage và hiệu ứng
                Vector2 closest = targetEnemy.GetComponent<Collider2D>()
                    ? targetEnemy.GetComponent<Collider2D>().ClosestPoint(transform.position)
                    : targetEnemy.transform.position;

                HitEffect(closest);
                event_Colision?.Invoke(targetEnemy);
                SimpleAudio.Instance.PlaySFX(Sound_Hit);
            }

            // ✅ Luôn tắt đạn dù enemy còn hay mất
            this.gameObject.SetActive(false);
        }
    }

    private void CheckDestroyDistance()
    {
        if (Vector2.Distance(this.transform.position, Character.transform.position) > distanceDestroy)
        {
            this.gameObject.SetActive(false);
        }
    }

    private void HitEffect(Vector3 position)
    {
        GameUtils.GetFromPool(hitEffect, GameManager.Instance.arrowSolider_HitEffect, position, Quaternion.identity, null, targetEnemy.transform);
    }

    public void OnAnimationHitEnd() => this.gameObject.SetActive(false);
}
