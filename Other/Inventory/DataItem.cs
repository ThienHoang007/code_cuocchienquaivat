using UnityEngine;

[CreateAssetMenu(fileName = "NewDataItem", menuName = "Game/DataItem")]
public class DataItem : ScriptableObject
{
    [Header("Basic Info")]
    public string itemNameKey;  // thay cho itemName
    public string id;
    public int price;
    [HideInInspector] public Sprite icon = null;

    [Space(10), Header("Stats Modifiers")]
    public float AttackModifier;
    public float HPModifier;
    public float DefenseModifier;
    public float TimeAttackModifier;
}
