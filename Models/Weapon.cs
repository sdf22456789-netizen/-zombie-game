namespace ZombieShooter.Models;

internal enum WeaponType
{
    Pistol,
    Smg,
    Shotgun,
    Rifle,
    Sniper,
    Rpg,
    Minigun,
    Knife
}

internal sealed class Weapon
{
    private Weapon(
        int slot,
        WeaponType type,
        string name,
        int unlockLevel,
        float damageMultiplier,
        float attackIntervalSeconds,
        int ammo,
        int maxAmmo,
        int bulletsPerShot = 1,
        float spreadRadians = 0f,
        float projectileSpeedMultiplier = 1f,
        int piercingTargets = 0,
        float explosionRadius = 0f)
    {
        Slot = slot;
        Type = type;
        Name = name;
        UnlockLevel = unlockLevel;
        DamageMultiplier = damageMultiplier;
        AttackIntervalSeconds = attackIntervalSeconds;
        Ammo = ammo;
        MaxAmmo = maxAmmo;
        BulletsPerShot = bulletsPerShot;
        SpreadRadians = spreadRadians;
        ProjectileSpeedMultiplier = projectileSpeedMultiplier;
        PiercingTargets = piercingTargets;
        ExplosionRadius = explosionRadius;
    }

    public int Slot { get; }
    public WeaponType Type { get; }
    public string Name { get; }
    public int UnlockLevel { get; }
    public float DamageMultiplier { get; }
    public float AttackIntervalSeconds { get; }
    public bool IsMelee => Type == WeaponType.Knife;
    public bool HasInfiniteAmmo => Type == WeaponType.Pistol;
    public int Ammo { get; private set; }
    public int MaxAmmo { get; }
    public bool HasAmmo => HasInfiniteAmmo || IsMelee || Ammo > 0;
    public int BulletsPerShot { get; }
    public float SpreadRadians { get; }
    public float ProjectileSpeedMultiplier { get; }
    public int PiercingTargets { get; }
    public float ExplosionRadius { get; }

    public int GetDamage(int playerBaseDamage)
    {
        return (int)Math.Ceiling(playerBaseDamage * DamageMultiplier);
    }

    public int AddAmmo(int amount)
    {
        if (HasInfiniteAmmo || IsMelee || amount <= 0)
        {
            return 0;
        }

        int added = Math.Min(amount, MaxAmmo - Ammo);
        Ammo += added;
        return added;
    }

    public bool TryConsumeAmmo()
    {
        if (HasInfiniteAmmo || IsMelee)
        {
            return true;
        }

        if (Ammo <= 0)
        {
            return false;
        }

        Ammo--;
        return true;
    }

    public static Weapon CreatePistol() => new(
        1, WeaponType.Pistol, "小手槍", 1, 1f, 0.35f, int.MaxValue, int.MaxValue);

    public static Weapon CreateSmg() => new(
        2, WeaponType.Smg, "衝鋒槍", 5, 0.5f, 0.10f, 90, 270,
        spreadRadians: 0.035f);

    public static Weapon CreateShotgun() => new(
        2, WeaponType.Shotgun, "散彈槍", 5, 0.6f, 0.75f, 18, 54,
        bulletsPerShot: 5, spreadRadians: 0.30f);

    public static Weapon CreateRifle(int ammo = 60) => new(
        2, WeaponType.Rifle, "突擊步槍", 15, 1f, 0.16f, ammo, 180);

    public static Weapon CreateSniper() => new(
        2, WeaponType.Sniper, "狙擊槍", 20, 3f, 1.10f, 15, 45,
        projectileSpeedMultiplier: 1.8f, piercingTargets: 4);

    public static Weapon CreateRpg() => new(
        2, WeaponType.Rpg, "榴彈發射器", 35, 2.5f, 1.40f, 8, 24,
        projectileSpeedMultiplier: 0.75f, explosionRadius: 105f);

    public static Weapon CreateMinigun() => new(
        2, WeaponType.Minigun, "加特林機槍", 50, 0.7f, 0.06f, 150, 450,
        spreadRadians: 0.055f);

    public static Weapon CreateKnife() => new(
        3, WeaponType.Knife, "小刀", 1, 1.5f, 0.45f, 0, 0);

    public static Weapon CreateByType(WeaponType type) => type switch
    {
        WeaponType.Smg => CreateSmg(),
        WeaponType.Shotgun => CreateShotgun(),
        WeaponType.Rifle => CreateRifle(),
        WeaponType.Sniper => CreateSniper(),
        WeaponType.Rpg => CreateRpg(),
        WeaponType.Minigun => CreateMinigun(),
        _ => throw new ArgumentOutOfRangeException(nameof(type), "只能拾取主武器。")
    };

    public static Weapon CreateRandomUnlocked(int level)
    {
        Span<WeaponType> unlocked = stackalloc WeaponType[6];
        int count = 0;
        if (level >= 5)
        {
            unlocked[count++] = WeaponType.Smg;
            unlocked[count++] = WeaponType.Shotgun;
        }
        if (level >= 15) unlocked[count++] = WeaponType.Rifle;
        if (level >= 20) unlocked[count++] = WeaponType.Sniper;
        if (level >= 35) unlocked[count++] = WeaponType.Rpg;
        if (level >= 50) unlocked[count++] = WeaponType.Minigun;

        return CreateByType(unlocked[Random.Shared.Next(count)]);
    }
}
