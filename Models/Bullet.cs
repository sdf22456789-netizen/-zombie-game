using System.Drawing;

namespace ZombieShooter.Models;

internal sealed class Bullet
{
    public const float Radius = 4f;
    private const float LifetimeSeconds = 2.5f;

    private int _hitsRemaining;
    private readonly HashSet<Zombie> _hitZombies = [];

    public Bullet(PointF position, PointF velocity, int damage, int piercingTargets = 0, float explosionRadius = 0f)
    {
        Position = position;
        Velocity = velocity;
        Damage = damage;
        _hitsRemaining = Math.Max(1, piercingTargets);
        ExplosionRadius = explosionRadius;
    }

    public PointF Position { get; private set; }

    public PointF Velocity { get; }

    public int Damage { get; }

    public float ExplosionRadius { get; }

    public bool IsExplosive => ExplosionRadius > 0f;

    public bool IsExpired { get; private set; }

    public bool HasHit(Zombie zombie) => _hitZombies.Contains(zombie);

    public void RegisterHit(Zombie zombie)
    {
        if (!_hitZombies.Add(zombie))
        {
            return;
        }

        _hitsRemaining--;
        if (_hitsRemaining <= 0 || IsExplosive)
        {
            IsExpired = true;
        }
    }

    public void Consume()
    {
        IsExpired = true;
    }

    public void Update(float deltaSeconds, Size clientSize)
    {
        Position = new PointF(
            Position.X + Velocity.X * deltaSeconds,
            Position.Y + Velocity.Y * deltaSeconds);

        _ageSeconds += deltaSeconds;
        IsExpired = _ageSeconds >= LifetimeSeconds
            || Position.X < -Radius || Position.X > clientSize.Width + Radius
            || Position.Y < -Radius || Position.Y > clientSize.Height + Radius;
    }

    private float _ageSeconds;
}
