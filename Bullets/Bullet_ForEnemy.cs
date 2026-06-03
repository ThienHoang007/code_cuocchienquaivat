using UnityEngine;

public class Bullet_ForEnemy : MonoBehaviour
{
    [Space(10)]
    [SerializeField] private GameObject hitEffect;
    [SerializeField] private float speedBullet;
    [SerializeField] private float distanceDestroy;
    [SerializeField] private AudioClip Sound_Hit;
    private Enemy enemy;
    private Character targetCharacter;
    private int damage;
    void Update()
    {
        MoveBullet();
        RotationBullet();
        CheckDestroyDistance();
    }
    public void InitBulletEnemy(Enemy enemy, Character character)
    {
        this.damage = (int)enemy.Attack;
        this.enemy = enemy;
        this.targetCharacter = character;
    }
    private void MoveBullet()
    {
        Vector2 dir = (targetCharacter.transform.position - this.transform.position).normalized;
        this.transform.position += (Vector3)dir * speedBullet * Time.deltaTime;
    }
    private void RotationBullet()
    {
        Vector2 direction = (targetCharacter.transform.position - this.transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        this.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Character")) return;

        Character Character = collision.GetComponent<Character>();

        if (Character == null)
        {
            return;
        }

        Vector2 closest = collision.ClosestPoint(transform.position);
        Character.OnTakeDamage(damage);
        DamageTextManager.Show(Character.transform.position, damage, Character.transform.localScale * -1);
        HitEffect(closest);
        SimpleAudio.Instance.PlaySFX(this.Sound_Hit);

        this.gameObject.SetActive(false);

    }
    private void CheckDestroyDistance()
    {
        if (Vector2.Distance(this.transform.position, enemy.transform.position) > distanceDestroy)
        {
            this.gameObject.SetActive(false);
        }
    }
    private void HitEffect(Vector3 position)
    {
        GameUtils.GetFromPool(hitEffect, GameManager.Instance.arrowSolider_HitEffect, position, Quaternion.identity);
    }
    public void OnAnimationHitEnd() => this.gameObject.SetActive(false);
}
