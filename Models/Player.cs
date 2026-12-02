using System.Drawing;

namespace ZombieShooter.Models;

internal enum UpgradeType
{
    MaxHealth,
    BaseDamage,
    MoveSpeed,
    AttackSpeed
}

internal sealed class Player
{
    public const float Radius = 18f;
    public const float DamageInvulnerabilitySeconds = 0.8f;
    public const int MaximumLevel = 100;

    private float _invulnerabilityRemaining;
    private readonly Weapon?[] _weapons;

    public Player(PointF position)
    {
        Position = position;
        _weapons = [Weapon.CreatePistol(), null, Weapon.CreateKnife()];
        Weapons = _weapons;
    }

    public PointF Position { get; set; }

    public float AimAngleRadians { get; set; }

    public float MoveSpeed => 280f * (1f + MoveSpeedUpgradeCount * 0.1f);

    public int Health { get; private set; } = 20;

    public int MaxHealth { get; private set; } = 20;

    public int BaseDamage { get; private set; } = 2;

    public int Gold { get; private set; }

    public int Grenades { get; private set; }

    public int ShieldCharges { get; private set; }

    public int Level { get; private set; } = 1;

    public int Experience { get; private set; }

    public int ExperienceToNextLevel => Level switch
    {
        <= 10 => 15,
        <= 30 => 20,
        <= MaximumLevel => 30,
        _ => 0
    };

    public bool IsExperienceLocked { get; private set; }

    public IReadOnlyList<Weapon?> Weapons { get; }

    public Weapon? MainWeapon => Weapons[1];

    public int SelectedWeaponIndex { get; private set; }

    public Weapon? CurrentWeapon => Weapons[SelectedWeaponIndex];

    public bool IsInvulnerable => _invulnerabilityRemaining > 0f;

    public int HealthUpgradeCount { get; private set; }

    public int DamageUpgradeCount { get; private set; }

    public int MoveSpeedUpgradeCount { get; private set; }

    public int AttackSpeedUpgradeCount { get; private set; }

    public float AttackSpeedMultiplier => 1f + AttackSpeedUpgradeCount * 0.1f;

    public void Update(float deltaSeconds)
    {
        _invulnerabilityRemaining = Math.Max(0f, _invulnerabilityRemaining - deltaSeconds);
    }

    public bool SelectWeapon(int slot)
    {
        int index = slot - 1;
        if (index < 0 || index >= Weapons.Count)
        {
            return false;
        }

        SelectedWeaponIndex = index;
        return true;
    }

    public void CycleWeapon(int direction)
    {
        int step = direction >= 0 ? 1 : -1;
        for (int attempt = 0; attempt < Weapons.Count; attempt++)
        {
            SelectedWeaponIndex = (SelectedWeaponIndex + step + Weapons.Count) % Weapons.Count;
            if (Weapons[SelectedWeaponIndex] is not null)
            {
                return;
            }
        }
    }

    public bool TakeDamage(int damage)
    {
        if (Health <= 0)
        {
            return false;
        }

        if (ShieldCharges > 0)
        {
            ShieldCharges--;
            return true;
        }

        if (IsInvulnerable)
        {
            return false;
        }

        Health = Math.Max(0, Health - Math.Max(0, damage));
        _invulnerabilityRemaining = DamageInvulnerabilitySeconds;
        return true;
    }

    public int AddGrenades(int amount)
    {
        int added = Math.Min(Math.Max(0, amount), 5 - Grenades);
        Grenades += added;
        return added;
    }

    public bool UseGrenade()
    {
        if (Grenades <= 0)
        {
            return false;
        }

        Grenades--;
        return true;
    }

    public bool AddShield()
    {
        if (ShieldCharges > 0)
        {
            return false;
        }

        ShieldCharges = 3;
        return true;
    }

    public Weapon? EquipMainWeapon(Weapon weapon)
    {
        Weapon? oldWeapon = _weapons[1];
        _weapons[1] = weapon;
        SelectedWeaponIndex = 1;
        return oldWeapon;
    }

    public Weapon? RemoveMainWeapon()
    {
        Weapon? oldWeapon = _weapons[1];
        _weapons[1] = null;
        if (SelectedWeaponIndex == 1)
        {
            SelectedWeaponIndex = 0;
        }
        return oldWeapon;
    }

    public int RestoreHealth(int amount)
    {
        int restored = Math.Min(Math.Max(0, amount), MaxHealth - Health);
        Health += restored;
        return restored;
    }

    public void RestoreFullHealth()
    {
        Health = MaxHealth;
    }

    public void AddGold(int amount)
    {
        Gold = Math.Max(0, Gold + amount);
    }

    public bool GainExperience(int amount)
    {
        if (amount <= 0 || IsExperienceLocked || Level >= MaximumLevel)
        {
            return false;
        }

        Experience += amount;
        while (Level < MaximumLevel && Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
            if (Level % 10 == 0)
            {
                IsExperienceLocked = true;
                Experience = ExperienceToNextLevel;
                return true;
            }
        }

        return false;
    }

    public void CompleteBossFight()
    {
        IsExperienceLocked = false;
        Experience = 0;
    }

    public int GetUpgradeCost(UpgradeType upgrade)
    {
        int count = GetUpgradeCount(upgrade);
        int initialCost = upgrade switch
        {
            UpgradeType.MaxHealth => 5,
            UpgradeType.BaseDamage => 15,
            UpgradeType.MoveSpeed => 20,
            UpgradeType.AttackSpeed => 25,
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };
        int priceIncrease = upgrade switch
        {
            UpgradeType.MaxHealth => 5,
            UpgradeType.BaseDamage => 5,
            UpgradeType.MoveSpeed => 15,
            UpgradeType.AttackSpeed => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };

        return CanUpgrade(upgrade) ? initialCost + count * priceIncrease : 0;
    }

    public bool CanUpgrade(UpgradeType upgrade) => upgrade switch
    {
        UpgradeType.MaxHealth => HealthUpgradeCount < 8,
        UpgradeType.BaseDamage => DamageUpgradeCount < 13,
        UpgradeType.MoveSpeed => MoveSpeedUpgradeCount < 5,
        UpgradeType.AttackSpeed => AttackSpeedUpgradeCount < 5,
        _ => false
    };

    public bool PurchaseUpgrade(UpgradeType upgrade)
    {
        int cost = GetUpgradeCost(upgrade);
        if (cost <= 0 || Gold < cost)
        {
            return false;
        }

        Gold -= cost;
        switch (upgrade)
        {
            case UpgradeType.MaxHealth:
                HealthUpgradeCount++;
                MaxHealth += 10;
                Health = Math.Min(MaxHealth, Health + 10);
                break;
            case UpgradeType.BaseDamage:
                DamageUpgradeCount++;
                BaseDamage = Math.Min(41, BaseDamage + 3);
                break;
            case UpgradeType.MoveSpeed:
                MoveSpeedUpgradeCount++;
                break;
            case UpgradeType.AttackSpeed:
                AttackSpeedUpgradeCount++;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(upgrade));
        }

        return true;
    }

    private int GetUpgradeCount(UpgradeType upgrade) => upgrade switch
    {
        UpgradeType.MaxHealth => HealthUpgradeCount,
        UpgradeType.BaseDamage => DamageUpgradeCount,
        UpgradeType.MoveSpeed => MoveSpeedUpgradeCount,
        UpgradeType.AttackSpeed => AttackSpeedUpgradeCount,
        _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
    };
}
