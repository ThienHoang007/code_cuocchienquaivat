using UnityEngine;

[CreateAssetMenu(fileName = "CharacterStatsTable", menuName = "Data/Character Stats Table")]
public class CharacterStatsTable : ScriptableObject
{
    public CharacterRole role;
    public GameObject character;
    public TypeButton typeButton;
    public Sprite sprite;
    public TypeCharacter typeCharacter;
    public int id;
    public string nameCharacter;
    public float damageDefaul, amorDefaul, hpDefaul;
    public string price_Coin;
    public float baseWeight;
    public int countStar;
    [TextArea] public string descriptionCharacter;
    [TextArea] public string descriptionCharacter_1;
    [TextArea] public string descriptionCharacter_2;
    [TextArea] public string descriptionCharacter_3;
}
public enum TypeButton
{
    Look, Unlook, BuyGem, BuyMoney
}
public enum TypeCharacter { Melle, Ranged }
public enum CharacterRole
{
    Marksman,   // Xạ thủ
    Fighter,    // Đấu sĩ
    Tank,       // Chống chịu
    Support     // Trợ thủ
}

