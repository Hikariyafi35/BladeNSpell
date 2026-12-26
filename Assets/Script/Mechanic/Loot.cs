using System;
using UnityEngine;

public enum LootEffectType
{
    None = 0,
    ArcaneBomb = 1,
    GemMagnet = 2
}

[CreateAssetMenu]
public class Loot : ScriptableObject
{
    public Sprite lootSprite;
    public string lootName;
    public int dropChance;
    public int expAmount;
    public int healthAmount;
    public LootEffectType specialEffect = LootEffectType.None;

    public Loot(String lootName, int dropChance)
    {
        this.lootName = lootName;
        this.dropChance = dropChance;
    }
}
