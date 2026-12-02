using System.Drawing;

namespace ZombieShooter.Models;

internal sealed class Explosion
{
    public const float DurationSeconds = 0.35f;

    public Explosion(PointF position, float radius)
    {
        Position = position;
        Radius = radius;
    }

    public PointF Position { get; }

    public float Radius { get; }

    public float RemainingSeconds { get; private set; } = DurationSeconds;

    public bool IsExpired => RemainingSeconds <= 0f;

    public void Update(float deltaSeconds)
    {
        RemainingSeconds = Math.Max(0f, RemainingSeconds - deltaSeconds);
    }
}
