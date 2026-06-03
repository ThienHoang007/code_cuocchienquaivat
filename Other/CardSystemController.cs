public class CardSystemController : Singleton<CardSystemController>
{
    public float scaleDamageUnit{ get; private set; } = 0;
    public float scaleDefUnit{ get; private set; } = 0;
    public float scaleHpUnit { get; private set; } = 0;
    public float takeHeal { get; private set; } = 0;
    public float reducaDamage { get; private set; } = 0;
    
    public void AddScaleDamageAllUnit()
    {
        scaleDamageUnit += .05f;

        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.AddAttackPercentMult(Character.TypeBuffStat.Card, scaleDamageUnit, false);
        }
    }
    public void AddScaleDefAllUnit()
    {
        scaleDefUnit += .05f;

        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.AddDefensePercentMult(Character.TypeBuffStat.Card, scaleDefUnit, false);
        }
    }
    public void AddScaleHpAllUnit()
    {
        scaleHpUnit += .05f;

        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.AddHPPercentMult(Character.TypeBuffStat.Card, scaleHpUnit, false);
        }
    }
    public void OnGoldRewardKill()
    {
        PlayerProgress.Instance.UpgrateGoldReward();
    }
    public void OnGoldRewardWave()
    {
        PlayerProgress.Instance.UpgrateGoldRewardWave();
    }
    public void OnAddUnit()
    {
        PlayerProgress.Instance.UpgrateUnits();
    }
    public void OnHeal()
    {
        this.takeHeal += .05f;
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.takeHeal = this.takeHeal;
        }
    }
    public void OnReduceDamage()
    {
        this.reducaDamage += .05f;
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.reducaDamage = this.reducaDamage;
        }
    }
    public void ResetAllCardBuffs()
    {
        scaleDamageUnit = 0f;
        scaleDefUnit = 0f;
        scaleHpUnit = 0f;
        takeHeal = 0f;
        reducaDamage = 0f;

        // Ghi đè lại buff của thẻ trên toàn đội về 0
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            // tham số cuối: true = overwrite (tuỳ API của bạn, nếu không có thì thêm hàm Set*PercentMult)
            c.AddAttackPercentMult(Character.TypeBuffStat.Card, 0f, true);
            c.AddDefensePercentMult(Character.TypeBuffStat.Card, 0f, true);
            c.AddHPPercentMult(Character.TypeBuffStat.Card, 0f, true);
            c.takeHeal = 0f;
            c.reducaDamage = 0f;
        }
    }

    /// Gọi khi có unit spawn mới, để set đúng buff hiện tại
    public void ReapplyTeamBuffs()
    {
        foreach (var c in CharacterManager.Instance.characters)
        {
            if (c == null) continue;
            c.AddAttackPercentMult(Character.TypeBuffStat.Card, scaleDamageUnit, true);
            c.AddDefensePercentMult(Character.TypeBuffStat.Card, scaleDefUnit, true);
            c.AddHPPercentMult(Character.TypeBuffStat.Card, scaleHpUnit, true);
            c.takeHeal = this.takeHeal;
            c.reducaDamage = this.reducaDamage;
        }
    }

}
