using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class DataSkill
{
    [Header("UI")]
    public Image image;              // Nút bấm
    public bool hasDamageArea;       // true = băng/lửa, false = hồi máu
    public UnityEvent onExecute;     // Sự kiện khi kích hoạt

    [Header("Cooldown UI")]
    public Image cooldownImage;      // Ảnh mask fill
    public TextMeshProUGUI cooldownText;        // Text hiển thị số giây

    [Header("Cooldown Settings")]
    public float cooldownTime = 5f;  // Thời gian hồi chiêu

    [HideInInspector] public bool isOnCooldown;
    [HideInInspector] public float currentCooldown;

    public int price;
}

public class SkillManager : MonoBehaviour
{
    [Header("Danh sách skill")]
    public DataSkill[] skills;

    [Header("Damage Area (Sprite world)")]
    public GameObject damageAreaPrefab;
    public Color normalColor = Color.white;
    public Color cancelColor = Color.red;

    [Header("Vùng hủy chiêu")]
    public RectTransform cancelZoneUI;

    [Header("Tween")]
    public float pressScale = 0.9f;
    public float tweenTime = 0.1f;

    [Header("Prefabs Skill")]
    [SerializeField] private GameObject perfab_RainFire;
    [SerializeField] private GameObject perfab_RainFrozen;

    private List<GameObject> fires = new();
    private List<GameObject> frozens = new();
    private List<GameObject> listPerfabFire = new();
    private List<GameObject> listHitFire = new();
    private List<GameObject> listPerfabFrozen = new();
    private List<GameObject> listHitFrozen = new();

    // --- Private ---
    private int currentIndex = -1;
    private bool isPressing;
    private GameObject currentArea;
    private SpriteRenderer areaRenderer;
    private readonly List<GameObject> pool = new();
    private Camera cam;
    private Vector3 mouseWorld;

    [Header("Sound")]
    [SerializeField] private AudioClip Sound_Frozen;
    [SerializeField] private AudioClip Sound_Fire;
    [SerializeField] private AudioClip Sound_Heal;

    void Awake() => cam = Camera.main;

    void Update()
    {
        Vector3 mouseScreen = Input.mousePosition;
        mouseWorld = cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, 0));
        mouseWorld.z = 0;

        HandleInput(mouseScreen);
        UpdateCooldowns();
    }

    private void HandleInput(Vector3 mouseScreen)
    {
        if (!GameManager.Instance.isPlaying) return;
        // 1️⃣ Nhấn chuột
        if (!isPressing && Input.GetMouseButtonDown(0))
        {
            currentIndex = GetSkillIndex(mouseScreen);
            if (currentIndex >= 0)
            {
                var skill = skills[currentIndex];

                if (skill.isOnCooldown) return; // không bấm được khi đang hồi
                if (GoldManager.Instance.CurrentGold < skill.price) return;

                isPressing = true;
                cancelZoneUI.gameObject.SetActive(true);

                skill.image.transform.DOScale(pressScale, tweenTime);

                // Spawn Area nếu skill có
                if (skill.hasDamageArea)
                {
                    currentArea = GameUtils.GetFromPool(
                        damageAreaPrefab, pool, mouseWorld, Quaternion.identity,
                        obj => obj.SetActive(false));

                    currentArea.transform.position = mouseWorld;
                    currentArea.SetActive(true);
                    areaRenderer = currentArea.GetComponent<SpriteRenderer>();
                    areaRenderer.color = normalColor;
                }
            }
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);
        }

        // 2️⃣ Giữ chuột
        if (isPressing && Input.GetMouseButton(0))
        {
            if (currentArea) currentArea.transform.position = mouseWorld;
            bool overCancel = CheckCancel(mouseScreen, mouseWorld);
            if (currentArea)
                areaRenderer.color = overCancel ? cancelColor : normalColor;
        }

        // 3️⃣ Nhả chuột
        if (isPressing && Input.GetMouseButtonUp(0))
        {
            bool cancel = CheckCancel(mouseScreen, mouseWorld);

            var skill = skills[currentIndex];
            skill.image.transform.DOScale(1f, tweenTime).SetEase(Ease.OutBack);

            if (!cancel)
            {
                if (!GoldManager.Instance.SpendGold(skill.price)) return;

                skill.onExecute?.Invoke();
                StartCooldown(currentIndex);
            }

            if (currentArea)
            {
                currentArea.SetActive(false);
                currentArea = null;
            }

            isPressing = false;
            cancelZoneUI.gameObject.SetActive(false);
            currentIndex = -1;
        }
        
        if(isPressing && !GameManager.Instance.isPlaying)
        {
            var skill = skills[currentIndex];
            skill.image.transform.DOScale(1f, tweenTime).SetEase(Ease.OutBack);
            
            if (currentArea)
            {
                currentArea.SetActive(false);
                currentArea = null;
            }

            isPressing = false;
            cancelZoneUI.gameObject.SetActive(false);
            currentIndex = -1;
        }
    }

    // ===== Cooldown =====
    private void StartCooldown(int index)
    {
        var skill = skills[index];
        skill.isOnCooldown = true;
        skill.currentCooldown = skill.cooldownTime;

        if (skill.cooldownImage)
        {
            skill.cooldownImage.fillAmount = 1f;
            skill.cooldownImage.gameObject.SetActive(true);
        }
        if (skill.cooldownText)
        {
            skill.cooldownText.text = Mathf.Ceil(skill.cooldownTime).ToString();
            skill.cooldownText.gameObject.SetActive(true);
        }
    }

    private void UpdateCooldowns()
    {
        foreach (var skill in skills)
        {
            if (!skill.isOnCooldown) continue;

            skill.currentCooldown -= Time.deltaTime;
            float remain = Mathf.Max(skill.currentCooldown, 0);

            if (skill.cooldownImage)
                skill.cooldownImage.fillAmount = remain / skill.cooldownTime;

            if (skill.cooldownText)
                skill.cooldownText.text = Mathf.Ceil(remain).ToString();

            if (remain <= 0)
            {
                skill.isOnCooldown = false;
                if (skill.cooldownImage)
                {
                    skill.cooldownImage.fillAmount = 0;
                    skill.cooldownImage.gameObject.SetActive(false);
                }
                if (skill.cooldownText)
                    skill.cooldownText.gameObject.SetActive(false);
            }
        }
    }

    // ===== Skill execute =====
    public void OnSkillRainFire()
    {
        GameUtils.GetFromPool(perfab_RainFire, fires, mouseWorld, Quaternion.identity, (g) =>
        {
            g.GetComponent<ArrowRainController>().InitArrowRain(0, 100, (e) =>
            {
                e.OnTakeDamage(e.HP * 5 / 100, TypeDamage.True);
                SimpleAudio.Instance.PlaySFX(this.Sound_Fire);
            }, listPerfabFire, listHitFire);
        });
    }

    public void OnSkillRainFrozen()
    {
        GameUtils.GetFromPool(perfab_RainFrozen, frozens, mouseWorld, Quaternion.identity, (g) =>
        {
            g.GetComponent<ArrowRainController>().InitArrowRain(0, 100, (e) =>
            {
                e.OnTakeDamage(e.HP * 1 / 100, TypeDamage.True);
                ApplyTimeAttackDown(e, 2f);
                SimpleAudio.Instance.PlaySFX(this.Sound_Frozen);
            }, listPerfabFrozen, listHitFrozen);
        });
    }
    public void OnSkillTakeHeal()
    {
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null || c.currentState == CharacterState.Die) continue;

            c.OnTakeHealth(c.HP * 30 / 100);
        }
        SimpleAudio.Instance.PlaySFX(Sound_Heal);
    }
    public void ApplyTimeAttackDown(Enemy enemy, float duration)
    {
        StatBonus statBonus = new StatBonus(0, 0, 0, enemy.TimeAttack / 2); // tăng thời gian giữa các đòn → giảm tốc độ đánh
        SpriteRenderer sprite = enemy.GetComponent<SpriteRenderer>();

        EffectData timeAttackDownEffect = new EffectData
        {
            type = EffectType.TimeAttackDown,
            duration = duration,

            onStart = () =>
            {
                enemy.AddStatBonusEnemy(statBonus);
                if (sprite != null)
                    sprite.color = new Color32(0x5E, 0x97, 0xFF, 0xFF); // xanh lam
            },

            onEnd = () =>
            {
                enemy.RemoveStatBonusEnemy(statBonus);
                if (sprite != null)
                    sprite.color = Color.white;
            }
        };

        enemy.ApplyEffect(timeAttackDownEffect);
    }

    // ===== Helper =====
    private int GetSkillIndex(Vector2 screenPos)
    {
        for (int i = 0; i < skills.Length; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(
                skills[i].image.rectTransform,
                screenPos,
                cam))
            {
                return i;
            }
        }
        return -1;
    }

    private bool CheckCancel(Vector3 screenPos, Vector3 worldPos)
    {
        return cancelZoneUI &&
               RectTransformUtility.RectangleContainsScreenPoint(cancelZoneUI, screenPos, cam);
    }
}
