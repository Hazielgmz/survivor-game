/// <summary>Damage contract for powers or projectile hit handlers.</summary>
public interface IDamageable
{
    void TakeDamage(float amount);
    bool IsDead { get; }
    float CurrentHealth { get; }
}

public interface ISlowable
{
    void SlowFor(float seconds);
}
