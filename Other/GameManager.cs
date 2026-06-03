using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class GameManager : Singleton<GameManager>
{
    public GameObject item_Perfab, star_Perfab;

    //card
    public List<CharacterStatsTable> allCharacters;

    [Space(10), Header("Variable Tham Chieu")]
    public GameObject effectLevelUp;
    public ScaleStats scaleStatsEnemy { get; private set; } = new ScaleStats(1,1,1);
    [HideInInspector] public bool isPlaying = false;

    [Space(10), Header("Line Text")]
    [SerializeField] private RectTransform lineText;
    [SerializeField] private TextMeshProUGUI text_LineText;
    private const string s1 = "Màn ";

    // --- wave
    public GameObject smokeEffect;
    public int totalWaves;

    [Space(10)]
    public CardController cardController;
    public EnemyDatabase enemyDatabase;
    public CardSystem cardSystem;
    public CameraController cameraController;
    public TutorialTypewriterOnceDW tutorialTypewriterOnceDW;
    public TableCharacterManager tableCharacterManager;
    public SettingsManager settingsManager;

    [Space(10)]
    public PopupSequencer gameWin;
    public PopupSequencer gameLose;

    [Space(10), Header("Popup Game Win")]
    [SerializeField] private Sprite coin;
    [SerializeField] private Sprite Gem;
    [SerializeField] private Sprite Potion;

    [SerializeField] private Button button_ClickAds;

    [SerializeField] private Image iconItem_1;
    [SerializeField] private TextMeshProUGUI text_AmountIcon1;

    [SerializeField] private Image iconItem_2;
    [SerializeField] private TextMeshProUGUI text_AmountIcon2;
    private bool isClampDouble = false;

    [Space(10), Header("Config")]
    [SerializeField] private float scaleUpDuration = 0.3f;
    [SerializeField] private float scaleDownDuration = 0.3f;
    [SerializeField] private float holdTime = 1.5f;          // thời gian giữ text
    [SerializeField] private float afterWaveDelay = 0.5f;    // delay giữa update wave và show card

    private Coroutine isDoneWave = null;

    [Header("Setting Set Pos Character")]
    [Header("References")]
    public Transform firstTarget;                 // Điểm đích chung mà toàn bộ line bar chạy đến ở phase 1
    public GameObject lineBarPrefab;              // Prefab line bar (1 object đơn giản có SpriteRenderer/Image)

    [Header("Tweens")]
    [Tooltip("Thời gian line bar chạy từ vị trí spawn -> firstTarget")]
    public float durationToFirst = 0.6f;
    [Tooltip("Thời gian line bar chạy từ firstTarget -> slot ban đầu của character")]
    public float durationBack = 0.6f;
    public Ease easeForward = Ease.OutCubic;
    public Ease easeBack = Ease.InOutCubic;
    [Header("NPC")]
    public Animator animator;

    // Pools (tuỳ bạn lưu thế nào, ở đây chỉ để giữ tham chiếu cho dễ clear)
    private readonly List<GameObject> _effectPoolRefs = new();
    private readonly List<GameObject> _lineBarPoolRefs = new();

    // Runtime
    private readonly List<LineBarTask> _tasks = new();
    private int _arrivedFirstCount = 0;
    private int _arrivedBackCount = 0;
    private bool _isRunning = false;

    [Header("UI Roots")]
    public RectTransform buttonPlaying;     // Khung/nút bấm "Play now"
    public RectTransform sliderRoot;        // Root chứa Slider (ẩn/hiện như button)
    public CanvasGroup sliderCanvas;        // CanvasGroup của sliderRoot để fade
    public Slider slider_CountDown;

    [Header("Config")]
    public int countDown = 3;
    public Vector3 showScale = new(.65f, .65f, .65f);
    public float showDur = 0.3f;
    public float hideDur = 0.3f;
    public Ease showEase = Ease.OutBack;
    public Ease hideEase = Ease.InBack;
    // ===== Last-10s SFX =====
    [SerializeField] private AudioClip sfxLast10s;     // Kéo clip vào đây
    [SerializeField] private bool sfxLast10sLoop = true;
    [SerializeField] private float last10sThreshold = 10f;

    private AudioSource last10sSource;
    private bool last10sStarted = false;


    // State
    private Coroutine coroutineButtonCountDown;
    private Tween tweenSliderValue, tweenShow, tweenHide;

    [Header("Sound")]
    public AudioClip Sound_Map;
    public AudioClip Sound_ShowCard;
    public AudioClip Sound_Button;

    [Space(10)]
    public AudioClip Sound_Thu;
    public AudioClip Sound_Xuat;
    public AudioClip Sound_CollectCoin;

    [Space(10)]
    public AudioClip Sound_GameWin;
    public AudioClip Sound_GameLose;

    [Space(10)]
    public AudioClip Sound_CharacterActive;

    [Space(10)]
    public AudioClip Sound_GamEnemy;
    public AudioClip SOund_GameEnemy_2;

    [SerializeField] private MapBossController mapBossController;

    [Space(10), Header("UI")]
    [SerializeField] private BasePopup popupSetting;

    [Space(10), Header("Enemy Die")]
    [SerializeField] private AudioClip die_1;
    [SerializeField] private AudioClip die_2;
    [SerializeField] private AudioClip die_3;
    [SerializeField] private AudioClip die_4;

    [Space(10)]
    public AudioClip GoldMergaActive;

    [HideInInspector] public int scaleAttack;
    [HideInInspector] public int scaleDefense;
    [HideInInspector] public int scaleHp;

    [HideInInspector] public List<GameObject> arrowRainPrefab = new();
    [HideInInspector] public List<GameObject> arrowRainHitEffect = new();
    [HideInInspector] public List<GameObject> arrowSolider = new();
    [HideInInspector] public List<GameObject> arrowSolider_HitEffect = new();
    [HideInInspector] public List<GameObject> arrowRains = new();
    [HideInInspector] public List<GameObject> healPriest = new();
    [HideInInspector] public List<GameObject> fronzenWizard = new();
    [HideInInspector] public List<GameObject> effectLevelUps = new();
    [HideInInspector] public List<GameObject> arrowEnemys = new();
    [HideInInspector] public List<GameObject> effetcEnemyDead = new();
    [HideInInspector] public List<GameObject> smokeEffects = new();

    [HideInInspector] public Data playerData { get; private set; } = null;

    [HideInInspector] public bool isShowButtonPlaying = true;
    
    [Space(10)]
    public Sprite iconAdd;
    public Sprite iconSwap;

    [HideInInspector] public Dictionary<int, int> CharacterLevel = new ();

    protected override void Awake()
    {
        base.Awake();
        playerData = SaveSystem.LoadData();

        cardController.InitCardController();
        enemyDatabase.Init();
        cardSystem.Init();
        settingsManager.Init();
        if(this.cameraController) this.cameraController.Init();
        if (this.tutorialTypewriterOnceDW) this.tutorialTypewriterOnceDW.Init();

        this.cameraController.isDrag = false;

        this.scaleStatsEnemy = GetScaleDamageStatsEnemy(this.playerData.islands.Find((island) => island.currentIsland).islandName);

        LevelSystem.Instance.Init();
        totalWaves = LevelSystem.Instance.GetCountWave();
        LevelSystem.Instance.NextSubWave();
        isPlaying = false;

        /// ui
        buttonPlaying.gameObject.SetActive(false);
        sliderRoot.gameObject.SetActive(false);
        sliderRoot.localScale = Vector3.zero;
        if (sliderCanvas != null) sliderCanvas.alpha = 0f;

        InitCharacterAdsForCardcontroller();
        InitCharacterLevelTable();
    }

    void Start()
    {
        cardController.cardPanel.SetActive(true);
        SimpleAudio.Instance.PlayMusic(Sound_Map);
    }
    private void InitCharacterLevelTable()
    {
        foreach(var c in this.allCharacters)
        {
            Data.CharacterData characterData = playerData.characterDatas.Find(cData => cData.id == c.id);
            if(characterData  == null) continue;
            
            CharacterLevel.Add(c.id, characterData.level);
        }
    }
    private ScaleStats GetScaleDamageStatsEnemy(TypeIsland typeIsland)
    {
        switch (typeIsland)
        {
            case TypeIsland.Lora:
                return new ScaleStats(1f, 1f, 1f);
            case TypeIsland.Veka:
                return new ScaleStats(1.2f, 1.2f, 2f);
            case TypeIsland.Niru:
                return new ScaleStats(1.4f, 1.4f, 3f);
            case TypeIsland.Sora:
                return new ScaleStats(1.6f, 1.6f, 4f);
            case TypeIsland.Tiru:
                return new ScaleStats(1.8f, 1.8f, 5f);
            case TypeIsland.Thap:
                return new ScaleStats(2f, 2f, 7f);;
            default: return new ScaleStats(1.4f, 1.4f, 1.7f);;
        }
    }
    private void InitCharacterAdsForCardcontroller()
    {
        CharacterStatsTable characterStatsTable = GetCharacterAds();
        if (characterStatsTable == null) return;

        foreach (var cd in playerData.characterDatas)
        {
            if (cd.id == characterStatsTable.id) return;
        }

        cardController.SetAdsOfferCharacter(characterStatsTable);
    }
    private CharacterStatsTable GetCharacterAds()
    {
        switch (LevelLoader.islandName)
        {
            case TypeIsland.Lora: return allCharacters.Find((c) => c.id == 9);
            case TypeIsland.Veka: return allCharacters.Find((c) => c.id == 4);
            case TypeIsland.Niru: return allCharacters.Find(c => c.id == 3);
            case TypeIsland.Sora: return allCharacters.Find(c => c.id == 7);
            case TypeIsland.Tiru: return allCharacters.Find(c => c.id == 6);
            default: return null;
        }
    }
    public AudioClip GetAudioClipDie()
    {
        int value = UnityEngine.Random.Range(0,5);
        switch(value)
        {
            case 0: return die_1;
            case 1: return die_2;
            case 2: return die_3;
            case 3: return die_4;
            default: return null;
        }
    }
    public void OnChosseCharacter()
    {
        cardController.cardPanel.SetActive(true);
    }
    #region Controller Wave
    public void CheckWinLose()
    {
        // Kiểm tra tất cả character còn sống?
        bool allCharactersDead = true;
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c != null && c.currentState != CharacterState.Die && c.gameObject.activeSelf)
            {
                allCharactersDead = false;
                break;
            }
        }

        // Kiểm tra tất cả enemy còn sống?
        bool allEnemysDead = true;
        foreach (var e in CharacterManager.Instance.enemies)
        {
            if (e != null && e.currentState != CharacterState.Die && e.gameObject.activeSelf)
            {
                allEnemysDead = false;
                break;
            }
        }

        if (allCharactersDead)
        {
            isPlaying = false;

            gameLose.Show();
            SimpleAudio.Instance.PlaySFX(Sound_GameLose);
        }
        else if (allEnemysDead)
        {
            isPlaying = false;

            StartCoroutine(StartDoneWaveAfterTime(1.5f));
        }
    }
    private void PLaySoundGamEnemy()
    {
        SimpleAudio.Instance.PlaySFX(UnityEngine.Random.Range(0, 2) == 1 ? this.Sound_GamEnemy : this.SOund_GameEnemy_2);
    }
    public void OnDoneWave()
    {
        if (isDoneWave == null)
        {
            if (LevelSystem.Instance.OnStartNewWave())
            {
                LevelSystem.Instance.NextSubWave();
                GoldManager.Instance.AddGold(PlayerProgress.Instance.goldRewardWave);
                PopupManager.Instance.isShowPopups = false;
                CharacterManager.Instance.SetCharacterAndEnemiIdle();
                PlayerProgress.Instance.ShowTextUnits(); PLaySoundGamEnemy();
                if (mapBossController && LevelSystem.Instance.isWaveLast()) mapBossController.ShowBoss();

                isDoneWave = StartCoroutine(DoneWaveSequence());
            }
            else // Win
            {
                Data.IslandProgress islandProgress = SaveSystem.GetIslandByType(LevelLoader.islandName, playerData.islands);
                if(islandProgress.isLastLevel())
                {
                    var dataIsland = GetDataByIslandLast(islandProgress.islandName);
                    bool isHaveIsland = false;
                    foreach(var i in playerData.islands)
                    {
                        if (i.islandName == dataIsland.name) isHaveIsland = true;
                    }

                    if(!isHaveIsland)
                    {
                        Data.IslandProgress islandProgress1 = new Data.IslandProgress(dataIsland.name, dataIsland.value);
                        playerData.islands.Add(islandProgress1);

                        SaveSystem.SaveData(playerData);
                    }

                    islandProgress.OnComplateIsland();

                }
                else islandProgress.currentLevel = Math.Max(LevelLoader.levelIndex + 1, islandProgress.currentLevel);

                SaveSystem.SaveData(playerData);

                gameWin.Show();
                SimpleAudio.Instance.PlaySFX(Sound_GameWin);
                if (LevelLoader.reward.coin != 0)
                {
                    UpdateUIReward_1(coin, LevelLoader.reward.coin.ToString());
                }
                if (LevelLoader.reward.potion != 0)
                {
                    UpdateUIReward_2(Potion, LevelLoader.reward.potion.ToString()); return;
                }

                if (LevelLoader.reward.gem != 0)
                {
                    UpdateUIReward_1(Gem, LevelLoader.reward.gem.ToString());
                }
                if (LevelLoader.reward.characterReward != null)
                {
                    UpdateUIReward_2(LevelLoader.reward.characterReward.sprite, "1", true);
                }
            }
        }
    }
    public (int value, TypeIsland name) GetDataByIslandLast(TypeIsland type)
    {
        switch (type)
        {
            case TypeIsland.Lora:
                return (8, TypeIsland.Veka);
            case TypeIsland.Veka:
                if(!playerData.boss.isUnlocked) playerData.boss.isUnlocked = true;
                return (8, TypeIsland.Niru);
            case TypeIsland.Niru:
                return (8, TypeIsland.Sora);
            case TypeIsland.Sora:
                return (8, TypeIsland.Tiru);
            case TypeIsland.Tiru:
                return (16, TypeIsland.Thap);
            default: return (0, TypeIsland.Thap);
        }

    } 
    private void UpdateUIReward_1(Sprite sprite, string amount)
    {
        iconItem_1.sprite = sprite;
        text_AmountIcon1.text = amount;
    }
    private void UpdateUIReward_2(Sprite sprite, string amount, bool isCharacter = false)
    {
        iconItem_2.GetComponent<RectTransform>().sizeDelta = new Vector2(128, 128);
        iconItem_2.sprite = sprite;
        text_AmountIcon2.text = amount;

        if (isCharacter) iconItem_2.GetComponent<RectTransform>().sizeDelta = new Vector2(680, 680);
    }
    public void OnClickHome()
    {
        GameUtils.ClaimLevelReward(isClampDouble);
        LoadingManager.Instance.LoadSceneAsync("Main");
    }
    public void OnClickWatchAds()
    {
        AdsBuffer.Instance.ShowRewarded(() =>
        {
            this.isClampDouble = true;
            button_ClickAds.gameObject.SetActive(false);
        });
    }
    public void OnClickHomeDefend() => LoadingManager.Instance.LoadSceneAsync("Main");
    private class LineBarTask
    {
        public Character character;
        public Vector3 slotPos;       // slot target của character
        public GameObject lineBarGO;
        public LineBarController lineBarCtrl;
    }

    /// <summary>
    /// Gọi hàm này để chạy toàn bộ trình tự.
    /// </summary>
    public void PlaySequenceForAllCharacters()
    {
        if (_isRunning) return;
        _isRunning = true;

        _tasks.Clear();
        _arrivedFirstCount = 0;
        _arrivedBackCount = 0;

        // Chuẩn bị tasks
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;

            // Tìm slot gốc của character
            Slot slot = SlotManager.Instance.FindSlotByCharacter(c);
            if (slot == null) continue;

            // Spawn effect tại vị trí hiện tại Character (nếu bạn muốn effect xuất hiện ngay đầu)
            
            SpawnLevelUpEffect(c.transform.position);

            animator.SetBool("Idle", false);
            animator.SetBool("Entry", true);

            SimpleAudio.Instance.PlaySFX(this.Sound_Thu);
            // Lưu slot position
            Vector3 slotPos = slot.slotTransform.position;

            // Spawn line bar tại vị trí hiện tại của character
            GameObject lineBar = null;
            GameUtils.GetFromPool(lineBarPrefab, _lineBarPoolRefs, c.transform.position, Quaternion.identity, (go) =>
            {
                lineBar = go;
                // Đảm bảo không có tween cũ còn treo
                var ctrl = lineBar.GetComponent<LineBarController>();
                if (ctrl == null) ctrl = lineBar.AddComponent<LineBarController>();
                ctrl.ResetState();

                // Ẩn character trong lúc chạy line
                c.gameObject.SetActive(false);

                // Lưu task
                _tasks.Add(new LineBarTask
                {
                    character = c,
                    slotPos = slotPos,
                    lineBarGO = lineBar,
                    lineBarCtrl = ctrl
                });
            });
        }

        // Nếu không có task nào, kết thúc
        if (_tasks.Count == 0)
        {
            _isRunning = false;
            return;
        }

        // PHASE 1: Tất cả line bar chạy đến firstTarget
        foreach (var t in _tasks)
        {
            t.lineBarCtrl.MoveTo(
                firstTarget.position,
                durationToFirst,
                easeForward,
                onComplete: () =>
                {
                    _arrivedFirstCount++;
                    if (_arrivedFirstCount >= _tasks.Count)
                    {
                        // Khi tất cả tới đích chung, chuyển sang PHASE 2
                        Phase2_ReturnToSlots();
                    }
                }
            );
        }
    }

    private void Phase2_ReturnToSlots()
    {
        // Từ firstTarget -> slot riêng của từng character
        foreach (var t in _tasks)
        {
            t.lineBarCtrl.MoveTo(
                t.slotPos,
                durationBack,
                easeBack,
                onComplete: () =>
                {
                    // Khi 1 line bar về đến slot:
                    // 1) Spawn effect
                    SpawnLevelUpEffect(t.slotPos);

                    // 2) Tắt line bar (trả về pool)
                    ReturnLineBar(t.lineBarGO);

                    // 3) Bật lại character + reposition + Init
                    t.character.transform.position = t.slotPos;
                    t.character.gameObject.SetActive(true);
                    t.character.Init();

                    _arrivedBackCount++;
                    if (_arrivedBackCount >= _tasks.Count)
                    {
                        // Done toàn bộ
                        _isRunning = false;
                    }

                    animator.SetBool("Idle", true);
                    animator.SetBool("Entry", false);
                }
            );
        }

        SimpleAudio.Instance.PlaySFX(this.Sound_Xuat);
    }


    private void SpawnLevelUpEffect(Vector3 pos)
    {
        GameUtils.GetFromPool(effectLevelUp, _effectPoolRefs, pos, Quaternion.identity, (g) =>
        {
            var p = g.GetComponent<ParticleSystem>();
            if (p != null)
            {
                p.Clear(true);
                p.Play(true);
            }
        });
    }

    private void ReturnLineBar(GameObject go)
    {
        // Tắt tween, trả pool
        var ctrl = go.GetComponent<LineBarController>();
        if (ctrl != null) ctrl.ResetState();
        go.SetActive(false); // Nếu bạn chưa có hàm này, có thể go.SetActive(false);
    }
    IEnumerator StartDoneWaveAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        OnDoneWave();
    }

    private IEnumerator DoneWaveSequence()
    {
        // 4️⃣ Cập nhật wave bar
        WaveBarController.Instance.OnWaveCLear(LevelSystem.Instance.currentWave);

        PlaySequenceForAllCharacters();
        yield return new WaitForSeconds(1f);

        // 1️⃣ Hiển thị lineText và scale lên
        lineText.gameObject.SetActive(true);
        lineText.localScale = Vector3.zero;
        text_LineText.text = s1 + LevelSystem.Instance.currentWave;

        Tween upTween = lineText.DOScale(new Vector3(.85f, .85f, .85f), scaleUpDuration).SetEase(Ease.OutBack);
        yield return upTween.WaitForCompletion();

        if (mapBossController) mapBossController.ShowNotifycationBoss();

        // 2️⃣ Giữ text trong holdTime
        yield return new WaitForSeconds(holdTime);

        // 3️⃣ Scale nhỏ lại rồi ẩn
        Tween downTween = lineText.DOScale(Vector3.zero, scaleDownDuration).SetEase(Ease.InBack);
        yield return downTween.WaitForCompletion();
        lineText.gameObject.SetActive(false);

        yield return new WaitForSeconds(afterWaveDelay);

        // 5️⃣ Hiện card cho người chơi chọn
        cardSystem.RollAndShow();
        isDoneWave = null;
    }
    // Ấn nút chơi ngay (bỏ đếm, ẩn UI, vào trận)
    public void OnClickStartNow()
    {
        // NEW: dừng SFX 10s cuối nếu đang phát
        StopLast10sSfx();

        // Hủy mọi tiến trình đếm & tween đang chạy
        if (coroutineButtonCountDown != null)
        {
            StopCoroutine(coroutineButtonCountDown);
            coroutineButtonCountDown = null;
        }
        KillTweens();

        // Ẩn UI (button + slider) bằng animation (chạy song song)
        StartCoroutine(HideCountdownUI());

        SimpleAudio.Instance.PlaySFX(this.Sound_Button);
    }

    // Gọi để hiện UI đếm ngược và bắt đầu đếm
    public void OnShowButtonPlaying()
    {
        PopupManager.Instance.isShowPopups = true;

        // NEW: đảm bảo không còn SFX cũ
        StopLast10sSfx();

        if (coroutineButtonCountDown != null) StopCoroutine(coroutineButtonCountDown);
        coroutineButtonCountDown = StartCoroutine(SetCountDownPlaying());
    }

    private IEnumerator SetCountDownPlaying()
    {
        // Chuẩn bị slider
        slider_CountDown.wholeNumbers = false;
        slider_CountDown.maxValue = countDown;
        slider_CountDown.value = countDown;

        // SHOW
        yield return ShowCountdownUI();

        // NEW: nếu thời lượng ban đầu đã <= ngưỡng thì phát ngay
        StartLast10sSfxIfNeeded();

        // Đếm mượt về 0 trong countDown giây
        tweenSliderValue = DOTween.To(
                                () => slider_CountDown.value,
                                v => slider_CountDown.value = v,
                                0f,
                                countDown
                           )
                           .SetEase(Ease.Linear)
                           .SetUpdate(true)
                           // NEW: mỗi frame kiểm tra để bắt đầu SFX khi vừa qua ngưỡng 10s
                           .OnUpdate(StartLast10sSfxIfNeeded);

        yield return tweenSliderValue.WaitForCompletion();

        // NEW: hết đếm thì dừng SFX
        StopLast10sSfx();

        // HIDE
        yield return HideCountdownUI();

        coroutineButtonCountDown = null;
        isPlaying = true;
        PlayerProgress.Instance.HideUnitsText();
        // StartBattle();
    }

    // ====== Anim helpers ======
    private IEnumerator ShowCountdownUI()
    {
        KillTweens();

        // Reset trạng thái và bật object
        buttonPlaying.localScale = Vector3.zero;
        sliderRoot.localScale = Vector3.zero;
        if (sliderCanvas != null) sliderCanvas.alpha = 0f;

        buttonPlaying.gameObject.SetActive(true);
        sliderRoot.gameObject.SetActive(true);

        // Sequence show cả 2
        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Join(buttonPlaying.DOScale(showScale, showDur).SetEase(showEase));
        seq.Join(sliderRoot.DOScale(showScale, showDur).SetEase(showEase));
        if (sliderCanvas != null)
            seq.Join(sliderCanvas.DOFade(1f, showDur * 0.9f));

        tweenShow = seq;
        yield return seq.WaitForCompletion();
    }

    private IEnumerator HideCountdownUI()
    {
        KillTweens();

        // NEW: ẩn là tắt luôn SFX (phòng khi bấm "Chơi ngay")
        StopLast10sSfx();

        isPlaying = true;
        PlayerProgress.Instance.HideUnitsText();
        PopupManager.Instance.HideAll();

        // Sequence hide cả 2
        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.Join(buttonPlaying.DOScale(Vector3.zero, hideDur).SetEase(hideEase));
        seq.Join(sliderRoot.DOScale(Vector3.zero, hideDur).SetEase(hideEase));
        if (sliderCanvas != null)
            seq.Join(sliderCanvas.DOFade(0f, hideDur * 0.9f));

        tweenHide = seq;
        yield return seq.WaitForCompletion();

        buttonPlaying.gameObject.SetActive(false);
        sliderRoot.gameObject.SetActive(false);
    }

    private void KillTweens()
    {
        if (tweenSliderValue != null && tweenSliderValue.IsActive()) tweenSliderValue.Kill();
        if (tweenShow != null && tweenShow.IsActive()) tweenShow.Kill();
        if (tweenHide != null && tweenHide.IsActive()) tweenHide.Kill();
    }
    private void StartLast10sSfxIfNeeded()
    {
        if (last10sStarted) return;
        if (slider_CountDown == null) return;

        if (slider_CountDown.value <= last10sThreshold && sfxLast10s != null)
        {
            if (last10sSource == null)
            {
                last10sSource = gameObject.AddComponent<AudioSource>();
                last10sSource.playOnAwake = false;
            }
            last10sSource.clip  = sfxLast10s;
            last10sSource.loop  = sfxLast10sLoop;
            last10sSource.Stop();
            last10sSource.Play();

            last10sStarted = true;
        }
    }

    private void StopLast10sSfx()
    {
        if (last10sSource != null && last10sSource.isPlaying)
            last10sSource.Stop();
        last10sStarted = false;
    }

    #endregion

    #region UI
    public void OnClickPopupSetting()
    {
        this.popupSetting.Show(() => Time.timeScale = 0);
    }
    public void OnClickHomeSetting()
    {
        Time.timeScale = 1;
        LoadingManager.Instance.LoadSceneAsync("Main");
    }
    public void OnClickContiuedSetting()
    {
        Time.timeScale = 1;
        this.popupSetting.Hide();
    }
    #endregion
}
public interface IInitializable
{
    void Init();
}