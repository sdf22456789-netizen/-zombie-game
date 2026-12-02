using System.Diagnostics;
using System.Drawing.Drawing2D;
using ZombieShooter.Models;

namespace ZombieShooter;

public sealed class Form1 : Form
{
    private const float FixedDeltaSeconds = 1f / 60f;
    private const double MaximumAccumulatedDeltaSeconds = 0.25d;
    private const float BulletSpeed = 760f;
    private const float PlayerPadding = Player.Radius + 4f;
    private const float ZombieSpawnIntervalSeconds = 1.8f;
    private const int MaximumZombieCount = 40;
    private const float KnifeRange = 120f;
    private const float KnifeHalfArcRadians = MathF.PI / 3f;
    private const float KnifeSwingDurationSeconds = 0.18f;

    private readonly System.Windows.Forms.Timer _gameTimer = new() { Interval = 16 };
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly HashSet<Keys> _pressedKeys = [];
    private readonly List<Bullet> _bullets = [];
    private readonly List<Zombie> _zombies = [];
    private readonly List<DropItem> _dropItems = [];
    private readonly List<Explosion> _explosions = [];
    private readonly Dictionary<UpgradeType, Button> _shopUpgradeButtons = [];
    private readonly DrawingResources _drawing = new();
    private readonly Player _player;

    private Panel? _shopPanel;
    private Label? _shopStatusLabel;
    private Button? _grenadeShopButton;
    private Button? _shieldShopButton;

    private long _previousFrameTicks;
    private double _accumulatedSeconds;
    private float _shotCooldown;
    private float _zombieSpawnCooldown = 1f;
    private float _knifeSwingRemaining;
    private float _knifeSwingAngle;
    private float _notificationRemaining;
    private float _mainWeaponHighlightRemaining;
    private string _eventNotification = string.Empty;
    private int _bossesDefeated;
    private bool _bossFightActive;
    private bool _isFiring;
    private Point _mousePosition;

    private sealed class DrawingResources : IDisposable
    {
        public readonly Pen GridPen = new(Color.FromArgb(34, 43, 48), 1f);
        public readonly SolidBrush CoinBrush = new(Color.FromArgb(245, 194, 66));
        public readonly SolidBrush SmallMedkitBrush = new(Color.FromArgb(92, 207, 135));
        public readonly SolidBrush LargeMedkitBrush = new(Color.FromArgb(225, 83, 87));
        public readonly SolidBrush WeaponDropBrush = new(Color.FromArgb(105, 190, 225));
        public readonly SolidBrush DropSymbolBrush = new(Color.FromArgb(27, 35, 38));
        public readonly Pen DropOutlinePen = new(Color.FromArgb(230, 238, 230), 1.5f);
        public readonly Font DropSymbolFont = new("Segoe UI", 9f, FontStyle.Bold);
        public readonly Font DropNameFont = new("Segoe UI", 8.5f, FontStyle.Bold);
        public readonly SolidBrush BulletBrush = new(Color.FromArgb(255, 215, 95));
        public readonly SolidBrush ExplosionBrush = new(Color.FromArgb(85, 255, 150, 45));
        public readonly Pen ExplosionPen = new(Color.FromArgb(220, 255, 198, 83), 3f);
        public readonly SolidBrush ZombieBrush = new(Color.FromArgb(180, 91, 73));
        public readonly SolidBrush BossBrush = new(Color.FromArgb(153, 63, 91));
        public readonly Pen ZombieOutlinePen = new(Color.FromArgb(235, 133, 100), 2f);
        public readonly Pen BossOutlinePen = new(Color.FromArgb(245, 155, 94), 3f);
        public readonly SolidBrush HealthBackBrush = new(Color.FromArgb(190, 25, 20, 20));
        public readonly SolidBrush HealthBrush = new(Color.FromArgb(225, 85, 65));
        public readonly SolidBrush KnifeSlashBrush = new(Color.FromArgb(75, 235, 245, 205));
        public readonly Pen KnifeSlashPen = new(Color.FromArgb(205, 235, 245, 205), 2f);
        public readonly SolidBrush PlayerBodyBrush = new(Color.FromArgb(76, 190, 132));
        public readonly SolidBrush PlayerCenterBrush = new(Color.FromArgb(35, 83, 65));
        public readonly SolidBrush PlayerBarrelBrush = new(Color.FromArgb(195, 207, 196));
        public readonly Pen PlayerOutlinePen = new(Color.FromArgb(195, 238, 210), 2f);
        public readonly Pen CrosshairPen = new(Color.FromArgb(220, 235, 235), 1.5f);
        public readonly SolidBrush HudPanelBrush = new(Color.FromArgb(190, 12, 17, 20));
        public readonly SolidBrush HudTextBrush = new(Color.FromArgb(232, 241, 238));
        public readonly SolidBrush HudAccentBrush = new(Color.FromArgb(112, 220, 165));
        public readonly SolidBrush ExperienceBackBrush = new(Color.FromArgb(100, 8, 12, 14));
        public readonly SolidBrush ExperienceBrush = new(Color.FromArgb(80, 190, 230));
        public readonly Font HudTitleFont = new("Segoe UI", 13f, FontStyle.Bold);
        public readonly Font HudBodyFont = new("Segoe UI", 10f, FontStyle.Regular);
        public readonly Font GameOverFont = new("Segoe UI", 24f, FontStyle.Bold);
        public readonly Font ShopTitleFont = new("Segoe UI", 18f, FontStyle.Bold);
        public readonly Font ShopCloseFont = new("Segoe UI", 10f, FontStyle.Bold);
        public readonly Font InventoryFont = new("Segoe UI", 9f, FontStyle.Bold);
        public readonly Font NotificationFont = new("Segoe UI", 11f, FontStyle.Bold);
        public readonly SolidBrush InventoryPanelBrush = new(Color.FromArgb(205, 12, 17, 20));
        public readonly SolidBrush InventoryHighlightBrush = new(Color.FromArgb(220, 236, 176, 48));
        public readonly Pen InventoryBorderPen = new(Color.FromArgb(185, 210, 210, 205), 1.5f);
        public readonly Pen InventorySelectedPen = new(Color.FromArgb(235, 112, 220, 165), 2f);
        public readonly Pen InventoryGoldPen = new(Color.FromArgb(255, 255, 208, 64), 3f);
        public readonly SolidBrush NotificationPanelBrush = new(Color.FromArgb(215, 15, 20, 23));
        public readonly SolidBrush NotificationTextBrush = new(Color.WhiteSmoke);
        public readonly SolidBrush BossPanelBrush = new(Color.FromArgb(210, 15, 16, 20));
        public readonly SolidBrush BossBarBackBrush = new(Color.FromArgb(235, 55, 35, 40));
        public readonly SolidBrush BossBarBrush = new(Color.FromArgb(235, 190, 55, 70));
        public readonly SolidBrush BossTextBrush = new(Color.WhiteSmoke);
        public readonly Font BossFont = new("Segoe UI", 10f, FontStyle.Bold);

        public void Dispose()
        {
            GridPen.Dispose();
            CoinBrush.Dispose();
            SmallMedkitBrush.Dispose();
            LargeMedkitBrush.Dispose();
            WeaponDropBrush.Dispose();
            DropSymbolBrush.Dispose();
            DropOutlinePen.Dispose();
            DropSymbolFont.Dispose();
            DropNameFont.Dispose();
            BulletBrush.Dispose();
            ExplosionBrush.Dispose();
            ExplosionPen.Dispose();
            ZombieBrush.Dispose();
            BossBrush.Dispose();
            ZombieOutlinePen.Dispose();
            BossOutlinePen.Dispose();
            HealthBackBrush.Dispose();
            HealthBrush.Dispose();
            KnifeSlashBrush.Dispose();
            KnifeSlashPen.Dispose();
            PlayerBodyBrush.Dispose();
            PlayerCenterBrush.Dispose();
            PlayerBarrelBrush.Dispose();
            PlayerOutlinePen.Dispose();
            CrosshairPen.Dispose();
            HudPanelBrush.Dispose();
            HudTextBrush.Dispose();
            HudAccentBrush.Dispose();
            ExperienceBackBrush.Dispose();
            ExperienceBrush.Dispose();
            HudTitleFont.Dispose();
            HudBodyFont.Dispose();
            GameOverFont.Dispose();
            ShopTitleFont.Dispose();
            ShopCloseFont.Dispose();
            InventoryFont.Dispose();
            NotificationFont.Dispose();
            InventoryPanelBrush.Dispose();
            InventoryHighlightBrush.Dispose();
            InventoryBorderPen.Dispose();
            InventorySelectedPen.Dispose();
            InventoryGoldPen.Dispose();
            NotificationPanelBrush.Dispose();
            NotificationTextBrush.Dispose();
            BossPanelBrush.Dispose();
            BossBarBackBrush.Dispose();
            BossBarBrush.Dispose();
            BossTextBrush.Dispose();
            BossFont.Dispose();
        }
    }

    public Form1()
    {
        Text = "射擊殭屍遊戲 - 核心原型";
        ClientSize = new Size(1024, 768);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(25, 30, 35);
        KeyPreview = true;
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer,
            true);
        UpdateStyles();

        _player = new Player(new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f));
        _mousePosition = new Point(ClientSize.Width / 2, ClientSize.Height / 2);

        _gameTimer.Tick += GameTimer_Tick;
        KeyDown += Form1_KeyDown;
        KeyUp += Form1_KeyUp;
        MouseMove += Form1_MouseMove;
        MouseDown += Form1_MouseDown;
        MouseUp += Form1_MouseUp;
        MouseWheel += Form1_MouseWheel;
        Deactivate += (_, _) =>
        {
            _pressedKeys.Clear();
            _isFiring = false;
        };

        CreateShopPanel();
        _previousFrameTicks = _stopwatch.ElapsedTicks;
        _gameTimer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _gameTimer.Dispose();
        }

        base.Dispose(disposing);

        if (disposing)
        {
            _drawing.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.HighSpeed;
        graphics.PixelOffsetMode = PixelOffsetMode.HighSpeed;
        graphics.Clear(BackColor);

        DrawGrid(graphics);
        DrawDropItems(graphics);
        DrawExplosions(graphics);
        DrawBullets(graphics);
        DrawZombies(graphics);
        DrawKnifeSwing(graphics);
        DrawPlayer(graphics);
        DrawCrosshair(graphics);
        DrawHud(graphics);
        DrawBossHealthBar(graphics);
        DrawNotificationBanner(graphics);
        DrawInventoryBar(graphics);
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        long currentTicks = _stopwatch.ElapsedTicks;
        double elapsedSeconds = (double)(currentTicks - _previousFrameTicks) / Stopwatch.Frequency;
        _previousFrameTicks = currentTicks;

        // Stopwatch supplies precise elapsed time; fixed 60 Hz steps keep movement, AI, and spawns frame-rate independent.
        _accumulatedSeconds += Math.Min(elapsedSeconds, MaximumAccumulatedDeltaSeconds);
        bool didUpdate = false;
        while (_accumulatedSeconds >= FixedDeltaSeconds)
        {
            UpdateGame(FixedDeltaSeconds);
            _accumulatedSeconds -= FixedDeltaSeconds;
            didUpdate = true;
        }

        if (didUpdate)
        {
            Invalidate();
        }
    }

    private void UpdateGame(float deltaSeconds)
    {
        if (_player.Health <= 0)
        {
            _isFiring = false;
            return;
        }

        UpdateAim();
        UpdatePlayerMovement(deltaSeconds);
        _player.Update(deltaSeconds);
        _knifeSwingRemaining = Math.Max(0f, _knifeSwingRemaining - deltaSeconds);
        _notificationRemaining = Math.Max(0f, _notificationRemaining - deltaSeconds);
        _mainWeaponHighlightRemaining = Math.Max(0f, _mainWeaponHighlightRemaining - deltaSeconds);
        _shotCooldown = Math.Max(0f, _shotCooldown - deltaSeconds);

        for (int i = _explosions.Count - 1; i >= 0; i--)
        {
            _explosions[i].Update(deltaSeconds);
            if (_explosions[i].IsExpired)
            {
                _explosions.RemoveAt(i);
            }
        }
        if (_isFiring && _shotCooldown <= 0f)
        {
            _shotCooldown = AttackWithCurrentWeapon();
        }

        _zombieSpawnCooldown -= deltaSeconds;
        if (_zombieSpawnCooldown <= 0f && _zombies.Count < MaximumZombieCount)
        {
            SpawnZombie();
            _zombieSpawnCooldown = ZombieSpawnIntervalSeconds * (_bossFightActive ? 2f : 1f);
        }

        foreach (Zombie zombie in _zombies)
        {
            if (zombie.IsDead)
            {
                continue;
            }

            zombie.Update(deltaSeconds, _player.Position);
            zombie.TryAttack(_player);
        }

        for (int i = _bullets.Count - 1; i >= 0; i--)
        {
            Bullet bullet = _bullets[i];
            bullet.Update(deltaSeconds, ClientSize);
            if (!bullet.IsExpired)
            {
                ResolveBulletHit(bullet);
            }

            if (bullet.IsExpired)
            {
                _bullets.RemoveAt(i);
            }
        }

        ProcessZombieDeaths();
        UpdateDropItems(deltaSeconds);
    }

    private void UpdatePlayerMovement(float deltaSeconds)
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (_pressedKeys.Contains(Keys.A)) horizontal -= 1f;
        if (_pressedKeys.Contains(Keys.D)) horizontal += 1f;
        if (_pressedKeys.Contains(Keys.W)) vertical -= 1f;
        if (_pressedKeys.Contains(Keys.S)) vertical += 1f;

        float length = MathF.Sqrt(horizontal * horizontal + vertical * vertical);
        if (length > 0f)
        {
            // Normalization keeps diagonal movement at the same speed as straight movement.
            horizontal /= length;
            vertical /= length;

            float movementMultiplier = _isFiring && _player.CurrentWeapon?.Type == WeaponType.Minigun ? 0.7f : 1f;
            _player.Position = new PointF(
                _player.Position.X + horizontal * _player.MoveSpeed * movementMultiplier * deltaSeconds,
                _player.Position.Y + vertical * _player.MoveSpeed * movementMultiplier * deltaSeconds);
        }

        float minX = Math.Min(PlayerPadding, ClientSize.Width / 2f);
        float minY = Math.Min(PlayerPadding, ClientSize.Height / 2f);
        float maxX = Math.Max(minX, ClientSize.Width - PlayerPadding);
        float maxY = Math.Max(minY, ClientSize.Height - PlayerPadding);
        _player.Position = new PointF(
            Math.Clamp(_player.Position.X, minX, maxX),
            Math.Clamp(_player.Position.Y, minY, maxY));
    }

    private void UpdateAim()
    {
        _mousePosition = PointToClient(Cursor.Position);
        float dx = _mousePosition.X - _player.Position.X;
        float dy = _mousePosition.Y - _player.Position.Y;
        if (dx != 0f || dy != 0f)
        {
            _player.AimAngleRadians = MathF.Atan2(dy, dx);
        }
    }

    private float AttackWithCurrentWeapon()
    {
        if (_player.Health <= 0)
        {
            return 0f;
        }

        Weapon? weapon = _player.CurrentWeapon;
        if (weapon is null)
        {
            return 0.15f;
        }

        if (!weapon.HasAmmo)
        {
            string emptyWeaponName = weapon.Name;
            _player.RemoveMainWeapon();
            ShowNotification($"【{emptyWeaponName}】彈藥耗盡，已切回手槍");
            return weapon.AttackIntervalSeconds / _player.AttackSpeedMultiplier;
        }

        if (weapon.IsMelee)
        {
            PerformKnifeSwing(weapon);
        }
        else if (weapon.TryConsumeAmmo())
        {
            FireBullets(weapon);
            if (!weapon.HasInfiniteAmmo && weapon.Ammo == 0)
            {
                string emptyWeaponName = weapon.Name;
                _player.RemoveMainWeapon();
                ShowNotification($"【{emptyWeaponName}】彈藥耗盡，已切回手槍");
            }
        }

        return weapon.AttackIntervalSeconds / _player.AttackSpeedMultiplier;
    }

    private void FireBullets(Weapon weapon)
    {
        UpdateAim();
        float baseAngle = _player.AimAngleRadians;
        int bulletCount = weapon.BulletsPerShot;
        for (int i = 0; i < bulletCount; i++)
        {
            float angle;
            if (bulletCount > 1)
            {
                float spreadStep = weapon.SpreadRadians / (bulletCount - 1);
                angle = baseAngle - weapon.SpreadRadians / 2f + spreadStep * i;
            }
            else
            {
                angle = baseAngle + (Random.Shared.NextSingle() - 0.5f) * weapon.SpreadRadians;
            }

            float directionX = MathF.Cos(angle);
            float directionY = MathF.Sin(angle);
            PointF spawnPosition = new(
                _player.Position.X + directionX * (Player.Radius + Bullet.Radius + 3f),
                _player.Position.Y + directionY * (Player.Radius + Bullet.Radius + 3f));
            PointF velocity = new(
                directionX * BulletSpeed * weapon.ProjectileSpeedMultiplier,
                directionY * BulletSpeed * weapon.ProjectileSpeedMultiplier);
            _bullets.Add(new Bullet(
                spawnPosition,
                velocity,
                weapon.GetDamage(_player.BaseDamage),
                weapon.PiercingTargets,
                weapon.ExplosionRadius));
        }
    }

    private void ShowNotification(string message, bool highlightMainWeapon = false)
    {
        _eventNotification = message;
        _notificationRemaining = 2.5f;
        if (highlightMainWeapon)
        {
            _mainWeaponHighlightRemaining = 1.5f;
        }
    }

    private void PerformKnifeSwing(Weapon weapon)
    {
        _knifeSwingAngle = _player.AimAngleRadians;
        _knifeSwingRemaining = KnifeSwingDurationSeconds;

        float facingX = MathF.Cos(_player.AimAngleRadians);
        float facingY = MathF.Sin(_player.AimAngleRadians);
        int damage = weapon.GetDamage(_player.BaseDamage);

        foreach (Zombie zombie in _zombies)
        {
            float dx = zombie.Position.X - _player.Position.X;
            float dy = zombie.Position.Y - _player.Position.Y;
            float distanceSquared = dx * dx + dy * dy;
            if (distanceSquared > KnifeRange * KnifeRange)
            {
                continue;
            }

            float angleToZombie = MathF.Atan2(dy, dx);
            float angleDifference = MathF.Atan2(
                MathF.Sin(angleToZombie - _player.AimAngleRadians),
                MathF.Cos(angleToZombie - _player.AimAngleRadians));
            if (MathF.Abs(angleDifference) > KnifeHalfArcRadians)
            {
                continue;
            }

            zombie.TakeDamage(damage);
            if (distanceSquared > 0f)
            {
                zombie.ApplyKnockback(dx, dy, 360f);
            }
            else
            {
                zombie.ApplyKnockback(facingX, facingY, 360f);
            }
        }
    }

    private void SpawnZombie()
    {
        PointF position = GetRandomEdgePosition(Zombie.Radius + 3f);
        _zombies.Add(Zombie.CreateForLevel(position, _player.Level, _bossesDefeated));
    }

    private void SpawnBoss(int level)
    {
        PointF position = GetRandomEdgePosition(37f);
        _zombies.Add(Zombie.CreateBoss(position, level));
        _bossFightActive = true;
        _zombieSpawnCooldown = Math.Max(_zombieSpawnCooldown, ZombieSpawnIntervalSeconds * 2f);
    }

    private PointF GetRandomEdgePosition(float offset)
    {
        int side = Random.Shared.Next(4);
        return side switch
        {
            0 => new PointF(Random.Shared.Next(Math.Max(1, ClientSize.Width)), -offset),
            1 => new PointF(ClientSize.Width + offset, Random.Shared.Next(Math.Max(1, ClientSize.Height))),
            2 => new PointF(Random.Shared.Next(Math.Max(1, ClientSize.Width)), ClientSize.Height + offset),
            _ => new PointF(-offset, Random.Shared.Next(Math.Max(1, ClientSize.Height)))
        };
    }

    private void ProcessZombieDeaths()
    {
        for (int i = _zombies.Count - 1; i >= 0; i--)
        {
            Zombie zombie = _zombies[i];
            if (!zombie.IsDead)
            {
                continue;
            }

            PointF deathPosition = zombie.Position;
            if (zombie.IsBoss)
            {
                _bossFightActive = false;
                _bossesDefeated++;
                _player.CompleteBossFight();
                foreach (Zombie remainingZombie in _zombies)
                {
                    if (!remainingZombie.IsBoss && !remainingZombie.IsDead)
                    {
                        remainingZombie.IncreaseAttackDamage(1);
                    }
                }

                _dropItems.Add(DropItem.CreateCoin(GetOffsetDropPosition(deathPosition), 20));
                _dropItems.Add(DropItem.CreateLargeMedkit(GetOffsetDropPosition(deathPosition)));
                _dropItems.Add(DropItem.CreateWeapon(
                    GetOffsetDropPosition(deathPosition),
                    Weapon.CreateRandomUnlocked(_player.Level)));
            }
            else
            {
                bool bossReached = _player.GainExperience(1);
                RollZombieDrops(deathPosition);
                if (bossReached)
                {
                    SpawnBoss(_player.Level);
                }
            }

            _zombies.RemoveAt(i);
        }
    }

    private void RollZombieDrops(PointF position)
    {
        // Each category is rolled independently, so a zombie may drop more than one item.
        if (Random.Shared.NextDouble() < 0.60)
        {
            _dropItems.Add(DropItem.CreateCoin(GetOffsetDropPosition(position)));
        }
        if (Random.Shared.NextDouble() < 0.12)
        {
            _dropItems.Add(DropItem.CreateSmallMedkit(GetOffsetDropPosition(position)));
        }
        if (Random.Shared.NextDouble() < 0.02)
        {
            _dropItems.Add(DropItem.CreateLargeMedkit(GetOffsetDropPosition(position)));
        }
        if (_player.Level >= 5 && Random.Shared.NextDouble() < 0.05)
        {
            _dropItems.Add(DropItem.CreateWeapon(
                GetOffsetDropPosition(position),
                Weapon.CreateRandomUnlocked(_player.Level)));
        }
    }

    private static PointF GetOffsetDropPosition(PointF position)
    {
        return new PointF(
            position.X + Random.Shared.Next(-21, 22),
            position.Y + Random.Shared.Next(-21, 22));
    }

    private void UpdateDropItems(float deltaSeconds)
    {
        for (int i = _dropItems.Count - 1; i >= 0; i--)
        {
            DropItem item = _dropItems[i];
            item.Update(deltaSeconds);
            if (item.IsExpired)
            {
                _dropItems.RemoveAt(i);
                continue;
            }

            float dx = item.Position.X - _player.Position.X;
            float dy = item.Position.Y - _player.Position.Y;
            float pickupRadius = DropItem.Radius + Player.Radius;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius || !TryPickupDrop(item))
            {
                continue;
            }

            _dropItems.RemoveAt(i);
        }
    }

    private bool TryPickupDrop(DropItem item)
    {
        switch (item.Type)
        {
            case DropItemType.Coin:
                _player.AddGold(item.Amount);
                return true;
            case DropItemType.SmallMedkit:
                return _player.RestoreHealth(item.Amount) > 0;
            case DropItemType.LargeMedkit:
                if (_player.Health >= _player.MaxHealth)
                {
                    return false;
                }
                _player.RestoreFullHealth();
                return true;
            case DropItemType.Weapon:
                if (item.Weapon is null)
                {
                    return false;
                }

                Weapon? equippedWeapon = _player.MainWeapon;
                if (equippedWeapon is null)
                {
                    _player.EquipMainWeapon(item.Weapon);
                    ShowNotification($"獲得武器：【{item.Weapon.Name}】(+{item.Weapon.Ammo} 發) — 按 [2] 切換使用", highlightMainWeapon: true);
                    return true;
                }

                if (equippedWeapon.Type != item.Weapon.Type)
                {
                    return false;
                }

                int addedAmmo = equippedWeapon.AddAmmo(item.Weapon.Ammo);
                if (addedAmmo > 0)
                {
                    ShowNotification($"彈藥補充：【{equippedWeapon.Name}】+{addedAmmo} 發", highlightMainWeapon: true);
                    return true;
                }

                _player.AddGold(5);
                ShowNotification($"【{equippedWeapon.Name}】彈藥已滿，轉換為 +5 金幣");
                return true;
            default:
                return false;
        }
    }

    private DropItem? FindNearbyReplacementWeapon()
    {
        Weapon? currentWeapon = _player.MainWeapon;
        if (currentWeapon is null)
        {
            return null;
        }

        const float replacementRange = 82f;
        float closestDistanceSquared = replacementRange * replacementRange;
        DropItem? closestItem = null;
        foreach (DropItem item in _dropItems)
        {
            if (item.Type != DropItemType.Weapon || item.Weapon is null || item.Weapon.Type == currentWeapon.Type)
            {
                continue;
            }

            float dx = item.Position.X - _player.Position.X;
            float dy = item.Position.Y - _player.Position.Y;
            float distanceSquared = dx * dx + dy * dy;
            if (distanceSquared < closestDistanceSquared)
            {
                closestDistanceSquared = distanceSquared;
                closestItem = item;
            }
        }

        return closestItem;
    }

    private void ReplaceNearbyWeapon()
    {
        DropItem? item = FindNearbyReplacementWeapon();
        if (item?.Weapon is null)
        {
            return;
        }

        Weapon newWeapon = item.Weapon;
        Weapon? oldWeapon = _player.EquipMainWeapon(newWeapon);
        if (oldWeapon is not null)
        {
            _player.AddGold(3);
        }

        _dropItems.Remove(item);
        string recoveredGold = oldWeapon is null ? string.Empty : "（舊槍回收 +3 金幣）";
        ShowNotification($"已替換武器：【{newWeapon.Name}】(+{newWeapon.Ammo} 發){recoveredGold}", highlightMainWeapon: true);
        Invalidate();
    }

    private void ResolveBulletHit(Bullet bullet)
    {
        foreach (Zombie zombie in _zombies)
        {
            if (zombie.IsDead || bullet.HasHit(zombie))
            {
                continue;
            }

            float dx = zombie.Position.X - bullet.Position.X;
            float dy = zombie.Position.Y - bullet.Position.Y;
            float hitRadius = zombie.CollisionRadius + Bullet.Radius;
            if (dx * dx + dy * dy <= hitRadius * hitRadius)
            {
                if (bullet.IsExplosive)
                {
                    ApplyExplosion(bullet.Position, bullet.ExplosionRadius, bullet.Damage);
                    bullet.Consume();
                    return;
                }

                zombie.TakeDamage(bullet.Damage);
                bullet.RegisterHit(zombie);
                if (bullet.IsExpired)
                {
                    return;
                }
            }
        }
    }

    private void ApplyExplosion(PointF center, float radius, int damage)
    {
        _explosions.Add(new Explosion(center, radius));
        float radiusSquared = radius * radius;
        foreach (Zombie zombie in _zombies)
        {
            if (zombie.IsDead)
            {
                continue;
            }

            float dx = zombie.Position.X - center.X;
            float dy = zombie.Position.Y - center.Y;
            if (dx * dx + dy * dy <= radiusSquared)
            {
                zombie.TakeDamage(damage);
                zombie.ApplyKnockback(dx, dy, 240f);
            }
        }
    }

    private void UseGrenade()
    {
        if (!_player.UseGrenade())
        {
            ShowNotification("沒有手榴彈。可在 B 商店購買。");
            return;
        }

        UpdateAim();
        const float maximumThrowRange = 280f;
        float dx = _mousePosition.X - _player.Position.X;
        float dy = _mousePosition.Y - _player.Position.Y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance > maximumThrowRange && distance > 0f)
        {
            float scale = maximumThrowRange / distance;
            dx *= scale;
            dy *= scale;
        }

        PointF target = new(_player.Position.X + dx, _player.Position.Y + dy);
        ApplyExplosion(target, 145f, _player.BaseDamage * 10);
        ShowNotification($"手榴彈爆炸！剩餘 {_player.Grenades} 顆");
        Invalidate();
    }

    private void CreateShopPanel()
    {
        Panel panel = new()
        {
            Size = new Size(560, 490),
            BackColor = Color.FromArgb(30, 39, 43),
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false
        };

        Label title = new()
        {
            AutoSize = true,
            Text = "暫停升級商店",
            Font = _drawing.ShopTitleFont,
            ForeColor = Color.FromArgb(130, 225, 175),
            Location = new Point(24, 16)
        };
        Label status = new()
        {
            AutoSize = true,
            Text = string.Empty,
            Font = _drawing.HudBodyFont,
            ForeColor = Color.WhiteSmoke,
            Location = new Point(27, 54)
        };
        panel.Controls.Add(title);
        panel.Controls.Add(status);
        _shopStatusLabel = status;

        (UpgradeType Type, string Name)[] upgrades =
        [
            (UpgradeType.MaxHealth, "生命上限 +10（並回復 10）"),
            (UpgradeType.BaseDamage, "基礎攻擊傷害 +3"),
            (UpgradeType.MoveSpeed, "移動速度 +10%"),
            (UpgradeType.AttackSpeed, "攻擊速度 +10%")
        ];

        for (int i = 0; i < upgrades.Length; i++)
        {
            (UpgradeType type, string name) = upgrades[i];
            Button button = new()
            {
                Location = new Point(26, 82 + i * 57),
                Size = new Size(506, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(48, 65, 68),
                ForeColor = Color.WhiteSmoke,
                Font = _drawing.HudBodyFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = name
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(90, 130, 120);
            button.Click += (_, _) => PurchaseShopUpgrade(type);
            panel.Controls.Add(button);
            _shopUpgradeButtons.Add(type, button);
        }

        Button grenadeButton = new()
        {
            Text = string.Empty,
            Location = new Point(26, 310),
            Size = new Size(506, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(86, 66, 42),
            ForeColor = Color.WhiteSmoke,
            Font = _drawing.HudBodyFont,
            TextAlign = ContentAlignment.MiddleLeft
        };
        grenadeButton.Click += (_, _) => PurchaseShopConsumable(grenade: true);
        panel.Controls.Add(grenadeButton);
        _grenadeShopButton = grenadeButton;

        Button shieldButton = new()
        {
            Text = string.Empty,
            Location = new Point(26, 358),
            Size = new Size(506, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 62, 86),
            ForeColor = Color.WhiteSmoke,
            Font = _drawing.HudBodyFont,
            TextAlign = ContentAlignment.MiddleLeft
        };
        shieldButton.Click += (_, _) => PurchaseShopConsumable(grenade: false);
        panel.Controls.Add(shieldButton);
        _shieldShopButton = shieldButton;

        Button closeButton = new()
        {
            Text = "關閉商店（B / Tab / Esc）",
            Location = new Point(26, 418),
            Size = new Size(506, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(75, 82, 83),
            ForeColor = Color.WhiteSmoke,
            Font = _drawing.ShopCloseFont
        };
        closeButton.Click += (_, _) => CloseShop();
        panel.Controls.Add(closeButton);

        Controls.Add(panel);
        _shopPanel = panel;
        Resize += (_, _) => CenterShopPanel();
        CenterShopPanel();
        UpdateShopPanel();
    }

    private void CenterShopPanel()
    {
        if (_shopPanel is null)
        {
            return;
        }

        _shopPanel.Location = new Point(
            Math.Max(0, (ClientSize.Width - _shopPanel.Width) / 2),
            Math.Max(0, (ClientSize.Height - _shopPanel.Height) / 2));
    }

    private void OpenShop()
    {
        if (_shopPanel is null || _shopPanel.Visible)
        {
            return;
        }

        _isFiring = false;
        _pressedKeys.Clear();
        _gameTimer.Stop();
        UpdateShopPanel();
        CenterShopPanel();
        _shopPanel.Visible = true;
        _shopPanel.BringToFront();
    }

    private void CloseShop()
    {
        if (_shopPanel is null || !_shopPanel.Visible)
        {
            return;
        }

        _shopPanel.Visible = false;
        _accumulatedSeconds = 0;
        _previousFrameTicks = _stopwatch.ElapsedTicks;
        _gameTimer.Start();
        Focus();
    }

    private void PurchaseShopUpgrade(UpgradeType upgrade)
    {
        _player.PurchaseUpgrade(upgrade);
        UpdateShopPanel();
        Invalidate();
    }

    private void PurchaseShopConsumable(bool grenade)
    {
        if (grenade)
        {
            if (_player.Gold >= 30 && _player.Grenades < 5)
            {
                _player.AddGold(-30);
                _player.AddGrenades(1);
                ShowNotification($"購買手榴彈成功（{_player.Grenades}/5）");
            }
        }
        else if (_player.Gold >= 40 && _player.ShieldCharges == 0 && _player.AddShield())
        {
            _player.AddGold(-40);
            ShowNotification("能量護盾已啟動，可抵擋 3 次傷害");
        }

        UpdateShopPanel();
        Invalidate();
    }

    private void UpdateShopPanel()
    {
        if (_shopStatusLabel is not null)
        {
            _shopStatusLabel.Text = $"金幣：{_player.Gold}　　等級：{_player.Level}　　選取升級後，遊戲會維持暫停。";
        }

        foreach ((UpgradeType upgrade, Button button) in _shopUpgradeButtons)
        {
            int cost = _player.GetUpgradeCost(upgrade);
            bool canUpgrade = _player.CanUpgrade(upgrade);
            string value = upgrade switch
            {
                UpgradeType.MaxHealth => $"目前 {_player.Health} / {_player.MaxHealth} HP ({_player.HealthUpgradeCount}/8)",
                UpgradeType.BaseDamage => $"目前傷害 {_player.BaseDamage} ({_player.DamageUpgradeCount}/13)",
                UpgradeType.MoveSpeed => $"目前 +{_player.MoveSpeedUpgradeCount * 10}% ({_player.MoveSpeedUpgradeCount}/5)",
                UpgradeType.AttackSpeed => $"目前 +{_player.AttackSpeedUpgradeCount * 10}% ({_player.AttackSpeedUpgradeCount}/5)",
                _ => string.Empty
            };
            string costText = canUpgrade ? $"{cost} 金幣" : "已升滿";
            button.Text = $"{button.Tag}　｜　{value}　｜　{costText}";
            button.Enabled = canUpgrade && _player.Gold >= cost;
        }

        if (_grenadeShopButton is not null)
        {
            _grenadeShopButton.Text = _player.Grenades >= 5
                ? "手榴彈（30 金幣）　｜　持有上限 5 顆（已滿）"
                : $"手榴彈（30 金幣）　｜　目前 {_player.Grenades}/5 顆";
            _grenadeShopButton.Enabled = _player.Gold >= 30 && _player.Grenades < 5;
        }

        if (_shieldShopButton is not null)
        {
            _shieldShopButton.Text = _player.ShieldCharges > 0
                ? $"能量護盾（40 金幣）　｜　剩餘 {_player.ShieldCharges} 次（不疊加）"
                : "能量護盾（40 金幣）　｜　可抵擋接下來 3 次傷害";
            _shieldShopButton.Enabled = _player.Gold >= 40 && _player.ShieldCharges == 0;
        }
    }

    private static void DrawTextAt(Graphics graphics, string text, Font font, Point location, Color color)
    {
        TextRenderer.DrawText(graphics, text, font, location, color, TextFormatFlags.NoPrefix);
    }

    private static void DrawCenteredText(Graphics graphics, string text, Font font, int centerX, int topY, Color color)
    {
        Size textSize = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPrefix);
        DrawTextAt(graphics, text, font, new Point(centerX - textSize.Width / 2, topY), color);
    }

    private void DrawGrid(Graphics graphics)
    {
        const int gridSpacing = 48;

        for (int x = 0; x < ClientSize.Width; x += gridSpacing)
        {
            graphics.DrawLine(_drawing.GridPen, x, 0, x, ClientSize.Height);
        }

        for (int y = 0; y < ClientSize.Height; y += gridSpacing)
        {
            graphics.DrawLine(_drawing.GridPen, 0, y, ClientSize.Width, y);
        }
    }

    private void DrawDropItems(Graphics graphics)
    {
        DropItem? replacementPrompt = FindNearbyReplacementWeapon();
        foreach (DropItem item in _dropItems)
        {
            if (item.IsFlashing && Environment.TickCount64 / 150 % 2 == 0)
            {
                continue;
            }

            float left = item.Position.X - DropItem.Radius;
            float top = item.Position.Y - DropItem.Radius;
            switch (item.Type)
            {
                case DropItemType.Coin:
                    graphics.FillEllipse(_drawing.CoinBrush, left, top, DropItem.Radius * 2f, DropItem.Radius * 2f);
                    graphics.DrawEllipse(_drawing.DropOutlinePen, left, top, DropItem.Radius * 2f, DropItem.Radius * 2f);
                    DrawCenteredText(graphics, item.Amount > 1 ? item.Amount.ToString() : "$",
                        _drawing.DropSymbolFont, (int)item.Position.X, (int)top + 1, _drawing.DropSymbolBrush.Color);
                    break;
                case DropItemType.SmallMedkit:
                case DropItemType.LargeMedkit:
                    SolidBrush medkitBrush = item.Type == DropItemType.SmallMedkit
                        ? _drawing.SmallMedkitBrush
                        : _drawing.LargeMedkitBrush;
                    graphics.FillEllipse(medkitBrush, left, top, DropItem.Radius * 2f, DropItem.Radius * 2f);
                    graphics.DrawLine(_drawing.DropOutlinePen, item.Position.X - 5f, item.Position.Y, item.Position.X + 5f, item.Position.Y);
                    graphics.DrawLine(_drawing.DropOutlinePen, item.Position.X, item.Position.Y - 5f, item.Position.X, item.Position.Y + 5f);
                    break;
                case DropItemType.Weapon:
                    graphics.FillEllipse(_drawing.WeaponDropBrush, left, top, DropItem.Radius * 2f, DropItem.Radius * 2f);
                    graphics.DrawLine(_drawing.DropOutlinePen, item.Position.X - 6f, item.Position.Y + 3f, item.Position.X + 6f, item.Position.Y - 3f);
                    graphics.DrawLine(_drawing.DropOutlinePen, item.Position.X - 2f, item.Position.Y + 6f, item.Position.X + 5f, item.Position.Y - 1f);
                    string weaponName = item.Weapon?.Name ?? "主武器";
                    DrawCenteredText(graphics, weaponName, _drawing.DropNameFont,
                        (int)item.Position.X, (int)top + 11, Color.WhiteSmoke);
                    if (ReferenceEquals(item, replacementPrompt))
                    {
                        DrawCenteredText(graphics, $"按 E 鍵替換：{weaponName}", _drawing.DropNameFont,
                            (int)item.Position.X, (int)top - 26, Color.Gold);
                    }
                    break;
            }
        }
    }

    private void DrawExplosions(Graphics graphics)
    {
        foreach (Explosion explosion in _explosions)
        {
            float radius = explosion.Radius;
            graphics.FillEllipse(
                _drawing.ExplosionBrush,
                explosion.Position.X - radius,
                explosion.Position.Y - radius,
                radius * 2f,
                radius * 2f);
            graphics.DrawEllipse(
                _drawing.ExplosionPen,
                explosion.Position.X - radius,
                explosion.Position.Y - radius,
                radius * 2f,
                radius * 2f);
        }
    }

    private void DrawBullets(Graphics graphics)
    {
        foreach (Bullet bullet in _bullets)
        {
            graphics.FillEllipse(
                _drawing.BulletBrush,
                bullet.Position.X - Bullet.Radius,
                bullet.Position.Y - Bullet.Radius,
                Bullet.Radius * 2f,
                Bullet.Radius * 2f);
        }
    }

    private void DrawZombies(Graphics graphics)
    {
        foreach (Zombie zombie in _zombies)
        {
            float radius = zombie.CollisionRadius;
            float left = zombie.Position.X - radius;
            float top = zombie.Position.Y - radius;
            graphics.FillEllipse(zombie.IsBoss ? _drawing.BossBrush : _drawing.ZombieBrush, left, top, radius * 2f, radius * 2f);
            graphics.DrawEllipse(zombie.IsBoss ? _drawing.BossOutlinePen : _drawing.ZombieOutlinePen, left, top, radius * 2f, radius * 2f);

            float healthBarWidth = zombie.IsBoss ? 68f : 34f;
            const float healthBarHeight = 5f;
            float healthRatio = (float)zombie.Health / zombie.MaxHealth;
            float barLeft = zombie.Position.X - healthBarWidth / 2f;
            float barTop = top - 9f;
            graphics.FillRectangle(_drawing.HealthBackBrush, barLeft, barTop, healthBarWidth, healthBarHeight);
            graphics.FillRectangle(_drawing.HealthBrush, barLeft, barTop, healthBarWidth * healthRatio, healthBarHeight);
        }
    }

    private void DrawKnifeSwing(Graphics graphics)
    {
        if (_knifeSwingRemaining <= 0f)
        {
            return;
        }

        float left = _player.Position.X - KnifeRange;
        float top = _player.Position.Y - KnifeRange;
        float startAngle = (_knifeSwingAngle - KnifeHalfArcRadians) * 180f / MathF.PI;
        graphics.FillPie(_drawing.KnifeSlashBrush, left, top, KnifeRange * 2f, KnifeRange * 2f, startAngle, 120f);
        graphics.DrawArc(_drawing.KnifeSlashPen, left, top, KnifeRange * 2f, KnifeRange * 2f, startAngle, 120f);
    }

    private void DrawPlayer(Graphics graphics)
    {
        GraphicsState state = graphics.Save();
        graphics.TranslateTransform(_player.Position.X, _player.Position.Y);
        graphics.RotateTransform(_player.AimAngleRadians * 180f / MathF.PI);

        if (_player.CurrentWeapon is { IsMelee: false })
        {
            graphics.FillRectangle(_drawing.PlayerBarrelBrush, 5f, -5f, Player.Radius + 11f, 10f);
        }
        else if (_player.CurrentWeapon?.IsMelee == true)
        {
            graphics.FillRectangle(_drawing.PlayerBarrelBrush, 5f, -2f, 15f, 4f);
        }

        graphics.FillEllipse(_drawing.PlayerBodyBrush, -Player.Radius, -Player.Radius, Player.Radius * 2f, Player.Radius * 2f);
        graphics.DrawEllipse(_drawing.PlayerOutlinePen, -Player.Radius, -Player.Radius, Player.Radius * 2f, Player.Radius * 2f);
        graphics.FillEllipse(_drawing.PlayerCenterBrush, -7f, -7f, 14f, 14f);
        graphics.Restore(state);
    }

    private void DrawCrosshair(Graphics graphics)
    {
        const int size = 7;
        graphics.DrawLine(_drawing.CrosshairPen, _mousePosition.X - size, _mousePosition.Y, _mousePosition.X + size, _mousePosition.Y);
        graphics.DrawLine(_drawing.CrosshairPen, _mousePosition.X, _mousePosition.Y - size, _mousePosition.X, _mousePosition.Y + size);
        graphics.DrawEllipse(_drawing.CrosshairPen, _mousePosition.X - 3, _mousePosition.Y - 3, 6, 6);
    }

    private void DrawHud(Graphics graphics)
    {
        const int panelX = 14;
        const int panelY = 14;
        const int panelWidth = 420;
        const int panelHeight = 188;
        graphics.FillRectangle(_drawing.HudPanelBrush, panelX, panelY, panelWidth, panelHeight);

        DrawTextAt(graphics, $"生命值  {_player.Health} / {_player.MaxHealth}", _drawing.HudTitleFont,
            new Point(26, 22), _drawing.HudAccentBrush.Color);
        DrawTextAt(graphics, $"金幣  {_player.Gold}　　護盾  {_player.ShieldCharges}", _drawing.HudBodyFont,
            new Point(26, 50), _drawing.HudTextBrush.Color);

        string levelText = $"等級 {_player.Level}　　殭屍 {_zombies.Count}{(_player.IsExperienceLocked ? "　Boss 戰經驗鎖定" : string.Empty)}";
        DrawTextAt(graphics, levelText, _drawing.HudBodyFont, new Point(26, 75), _drawing.HudTextBrush.Color);

        int experienceTarget = _player.ExperienceToNextLevel;
        string experienceText = experienceTarget > 0
            ? $"經驗 {_player.Experience} / {experienceTarget}"
            : "已達最高等級";
        DrawTextAt(graphics, experienceText, _drawing.HudBodyFont, new Point(26, 100), _drawing.HudTextBrush.Color);
        graphics.FillRectangle(_drawing.ExperienceBackBrush, 145, 105, 270, 14);
        if (experienceTarget > 0)
        {
            float ratio = Math.Clamp((float)_player.Experience / experienceTarget, 0f, 1f);
            graphics.FillRectangle(_drawing.ExperienceBrush, 145, 105, 270 * ratio, 14);
        }

        Weapon? weapon = _player.CurrentWeapon;
        string weaponName = weapon?.Name ?? "空";
        string ammunition = weapon is null ? "—" : weapon.HasInfiniteAmmo ? "∞" : weapon.IsMelee ? "無限" : $"{weapon.Ammo}/{weapon.MaxAmmo}";
        DrawTextAt(graphics, $"目前：{weaponName}　彈藥：{ammunition}", _drawing.HudBodyFont,
            new Point(26, 128), _drawing.HudTextBrush.Color);
        DrawTextAt(graphics, "WASD 移動　左鍵攻擊　滾輪換武器　B 商店", _drawing.HudBodyFont,
            new Point(26, 153), _drawing.HudTextBrush.Color);

        if (_player.Health <= 0)
        {
            const string message = "遊戲結束";
            Size messageSize = TextRenderer.MeasureText(message, _drawing.GameOverFont, Size.Empty, TextFormatFlags.NoPrefix);
            DrawCenteredText(graphics, message, _drawing.GameOverFont, ClientSize.Width / 2,
                ClientSize.Height / 2 - messageSize.Height / 2, Color.IndianRed);
        }
    }

    private void DrawBossHealthBar(Graphics graphics)
    {
        Zombie? boss = _zombies.FirstOrDefault(zombie => zombie.IsBoss && !zombie.IsDead);
        if (boss is null)
        {
            return;
        }

        const float barWidth = 430f;
        const float barHeight = 16f;
        float left = ClientSize.Width - barWidth - 24f;
        graphics.FillRectangle(_drawing.BossPanelBrush, left - 12f, 10f, barWidth + 24f, 43f);
        DrawTextAt(graphics, $"Boss Lv.{boss.BossLevel}　{boss.Health} / {boss.MaxHealth}", _drawing.BossFont,
            new Point((int)left, 11), _drawing.BossTextBrush.Color);
        graphics.FillRectangle(_drawing.BossBarBackBrush, left, 32f, barWidth, barHeight);
        graphics.FillRectangle(_drawing.BossBarBrush, left, 32f, barWidth * boss.Health / boss.MaxHealth, barHeight);
    }

    private void DrawNotificationBanner(Graphics graphics)
    {
        if (_notificationRemaining <= 0f || string.IsNullOrEmpty(_eventNotification))
        {
            return;
        }

        Rectangle bounds = new(80, ClientSize.Height - 135, ClientSize.Width - 160, 44);
        graphics.FillRectangle(_drawing.NotificationPanelBrush, bounds);
        Size textSize = TextRenderer.MeasureText(_eventNotification, _drawing.NotificationFont, Size.Empty, TextFormatFlags.NoPrefix);
        DrawTextAt(graphics, _eventNotification, _drawing.NotificationFont,
            new Point((ClientSize.Width - textSize.Width) / 2, bounds.Y + (bounds.Height - textSize.Height) / 2),
            _drawing.NotificationTextBrush.Color);
    }

    private void DrawInventoryBar(Graphics graphics)
    {
        const int slotHeight = 70;
        const int gap = 8;
        int y = ClientSize.Height - slotHeight - 12;
        int startX = (ClientSize.Width - 654) / 2;
        Rectangle pistolSlot = new(startX, y, 150, slotHeight);
        Rectangle mainWeaponSlot = new(startX + 150 + gap, y, 190, slotHeight);
        Rectangle knifeSlot = new(startX + 150 + gap + 190 + gap, y, 150, slotHeight);
        Rectangle grenadeSlot = new(startX + 150 + gap + 190 + gap + 150 + gap, y, 140, slotHeight);

        Weapon? pistol = _player.Weapons[0];
        Weapon? mainWeapon = _player.MainWeapon;
        Weapon? knife = _player.Weapons[2];
        DrawInventorySlot(graphics, pistolSlot, "[1] 手槍", pistol is null ? "空" : "彈藥 ∞", _player.SelectedWeaponIndex == 0);

        bool flashMainWeapon = _mainWeaponHighlightRemaining > 0f && Environment.TickCount64 / 120 % 2 == 0;
        string mainName = mainWeapon?.Name ?? "空";
        string mainAmmo = mainWeapon is null ? "尚未取得主武器" : $"彈藥 {mainWeapon.Ammo} / {mainWeapon.MaxAmmo}";
        DrawInventorySlot(graphics, mainWeaponSlot, $"[2] {mainName}", mainAmmo, _player.SelectedWeaponIndex == 1, flashMainWeapon);
        DrawInventorySlot(graphics, knifeSlot, "[3] 小刀", knife is null ? "空" : "近戰武器", _player.SelectedWeaponIndex == 2);
        DrawInventorySlot(graphics, grenadeSlot, $"[G] 手榴彈 × {_player.Grenades}", "右鍵或 G 使用", false);
    }

    private void DrawInventorySlot(Graphics graphics, Rectangle bounds, string title, string detail, bool selected, bool goldFlash = false)
    {
        graphics.FillRectangle(_drawing.InventoryPanelBrush, bounds);
        Pen borderPen = goldFlash
            ? _drawing.InventoryGoldPen
            : selected
                ? _drawing.InventorySelectedPen
                : _drawing.InventoryBorderPen;
        graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

        DrawTextAt(graphics, title, _drawing.InventoryFont, new Point(bounds.X + 8, bounds.Y + 6), Color.WhiteSmoke);
        DrawTextAt(graphics, detail, _drawing.HudBodyFont, new Point(bounds.X + 8, bounds.Y + 37), Color.Gainsboro);
    }

    private void Form1_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode is Keys.B or Keys.Tab)
        {
            if (_shopPanel?.Visible == true)
            {
                CloseShop();
            }
            else
            {
                OpenShop();
            }

            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Escape && _shopPanel?.Visible == true)
        {
            CloseShop();
            e.Handled = true;
            return;
        }

        if (_shopPanel?.Visible == true)
        {
            return;
        }

        if (e.KeyCode == Keys.E)
        {
            ReplaceNearbyWeapon();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.G)
        {
            UseGrenade();
            e.Handled = true;
            return;
        }

        if (e.KeyCode is Keys.W or Keys.A or Keys.S or Keys.D)
        {
            _pressedKeys.Add(e.KeyCode);
            e.Handled = true;
        }

        int weaponSlot = e.KeyCode switch
        {
            Keys.D1 or Keys.NumPad1 => 1,
            Keys.D2 or Keys.NumPad2 => 2,
            Keys.D3 or Keys.NumPad3 => 3,
            _ => 0
        };
        if (weaponSlot != 0 && _player.SelectWeapon(weaponSlot))
        {
            _shotCooldown = 0f;
            e.Handled = true;
            Invalidate();
        }
    }

    private void Form1_KeyUp(object? sender, KeyEventArgs e)
    {
        _pressedKeys.Remove(e.KeyCode);
    }

    private void Form1_MouseMove(object? sender, MouseEventArgs e)
    {
        _mousePosition = e.Location;
    }

    private void Form1_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            UseGrenade();
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _isFiring = true;
        _shotCooldown = AttackWithCurrentWeapon();
        Invalidate();
    }

    private void Form1_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isFiring = false;
        }
    }

    private void Form1_MouseWheel(object? sender, MouseEventArgs e)
    {
        if (_shopPanel?.Visible == true || e.Delta == 0)
        {
            return;
        }

        _player.CycleWeapon(e.Delta);
        _shotCooldown = 0f;
        Invalidate();
    }
}
