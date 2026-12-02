using System.Drawing;

namespace ZombieShooter.Models;

internal sealed class Zombie
{
    public const float Radius = 16f;
    public const float BaseMoveSpeed = 72f;
    public const float AttackIntervalSeconds = 0.8f;

    private const float KnockbackDamping = 5f;
    private float _attackCooldown;
    private PointF _knockbackVelocity;

    public Zombie(PointF position, int health = 15, int attackDamage = 1, bool isBoss = false, int bossLevel = 0)
    {
        Position = position;
        Health = health;
        MaxHealth = health;
        AttackDamage = attackDamage;
        IsBoss = isBoss;
        BossLevel = bossLevel;
    }

    public bool IsBoss { get; }

    public int BossLevel { get; }

    public float CollisionRadius => IsBoss ? 34f : Radius;

    public float MoveSpeed => IsBoss ? 48f : BaseMoveSpeed;

    public float CurrentAttackInterval => IsBoss ? 1.2f : AttackIntervalSeconds;

    public static Zombie CreateForLevel(PointF position, int level, int defeatedBosses)
    {
        int health = 15 + level / 5 * 3;
        return new Zombie(position, health, 1 + defeatedBosses);
    }

    public static Zombie CreateBoss(PointF position, int level)
    {
        int stage = level / 10;
        int health = level <= 50
            ? stage * 200
            : 1000 + (stage - 5) * 400;
        int attackDamage = stage + 2;
        return new Zombie(position, health, attackDamage, isBoss: true, bossLevel: level);
    }

    public PointF Position { get; private set; }

    public int Health { get; private set; }

    public int MaxHealth { get; }

    public int AttackDamage { get; private set; }

    public bool IsDead => Health <= 0;

    public void Update(float deltaSeconds, PointF target)
    {
        _attackCooldown = Math.Max(0f, _attackCooldown - deltaSeconds);

        float dx = target.X - Position.X;
        float dy = target.Y - Position.Y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        float directionX = distance > 0f ? dx / distance : 0f;
        float directionY = distance > 0f ? dy / distance : 0f;

        float damping = MathF.Exp(-KnockbackDamping * deltaSeconds);
        _knockbackVelocity = new PointF(_knockbackVelocity.X * damping, _knockbackVelocity.Y * damping);

        Position = new PointF(
            Position.X + (directionX * MoveSpeed + _knockbackVelocity.X) * deltaSeconds,
            Position.Y + (directionY * MoveSpeed + _knockbackVelocity.Y) * deltaSeconds);
    }

    public bool TryAttack(Player player)
    {
        float dx = player.Position.X - Position.X;
        float dy = player.Position.Y - Position.Y;
        float attackRange = CollisionRadius + Player.Radius + 2f;
        if (_attackCooldown > 0f || dx * dx + dy * dy > attackRange * attackRange)
        {
            return false;
        }

        _attackCooldown = CurrentAttackInterval;
        return player.TakeDamage(AttackDamage);
    }

    public void IncreaseAttackDamage(int amount)
    {
        if (!IsBoss)
        {
            AttackDamage += Math.Max(0, amount);
        }
    }

    public bool TakeDamage(int damage)
    {
        Health = Math.Max(0, Health - Math.Max(0, damage));
        return IsDead;
    }

    public void ApplyKnockback(float directionX, float directionY, float force)
    {
        float length = MathF.Sqrt(directionX * directionX + directionY * directionY);
        if (length <= 0f)
        {
            return;
        }

        _knockbackVelocity = new PointF(
            _knockbackVelocity.X + directionX / length * force,
            _knockbackVelocity.Y + directionY / length * force);
    }
}
