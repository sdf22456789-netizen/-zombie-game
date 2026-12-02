using System.Drawing;

namespace ZombieShooter.Models;

internal enum DropItemType
{
    Coin,
    SmallMedkit,
    LargeMedkit,
    Weapon
}

internal sealed class DropItem
{
    public const float Radius = 10f;
    public const float LifetimeSeconds = 20f;

    private float _ageSeconds;

    private DropItem(PointF position, DropItemType type, int amount, Weapon? weapon)
    {
        Position = position;
        Type = type;
        Amount = amount;
        Weapon = weapon;
    }

    public PointF Position { get; }

    public DropItemType Type { get; }

    public int Amount { get; }

    public Weapon? Weapon { get; }

    public float RemainingSeconds => Math.Max(0f, LifetimeSeconds - _ageSeconds);

    public bool IsFlashing => RemainingSeconds <= 3f;

    public bool IsExpired => _ageSeconds >= LifetimeSeconds;

    public void Update(float deltaSeconds)
    {
        _ageSeconds += deltaSeconds;
    }

    public static DropItem CreateCoin(PointF position, int amount = 1) =>
        new(position, DropItemType.Coin, amount, null);

    public static DropItem CreateSmallMedkit(PointF position) =>
        new(position, DropItemType.SmallMedkit, 3, null);

    public static DropItem CreateLargeMedkit(PointF position) =>
        new(position, DropItemType.LargeMedkit, 0, null);

    public static DropItem CreateWeapon(PointF position, Weapon weapon) =>
        new(position, DropItemType.Weapon, 0, weapon);
}
