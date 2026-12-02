namespace TheLastSasak.Data
{
    public enum WeaponType
    {
        Sword,
        Dagger,
        Spear,
        Axe,
        Bow,
        Other
    }

    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    public enum ParryType
    {
        Quick,
        Balanced,
        Heavy,
        Extended,
        Evade
    }

    public enum EnemyTier
    {
        Normal,
        Elite,
        Miniboss,
        Boss
    }

    public enum EnemyRole
    {
        Melee,
        Swarm,
        Assassin,
        Tank,
        Ranged,
        Support,
        Mage,
        Boss
    }

    public enum DropSourceType
    {
        Enemy,
        Boss,
        Chest,
        Breakable,
        Quest
    }

    public enum TelegraphShapeType
    {
        Circle,
        Cone,
        Line,
        ExpandingRing
    }
}
