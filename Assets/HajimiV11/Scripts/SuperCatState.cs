using System;

// Pure state, kept independent of rendering and keyboard input for deterministic checks.
public sealed class SuperCatState
{
    public const float Duration = 15f;
    public const float MaximumEnergy = 100f;
    public float Energy { get; private set; }
    public float Remaining { get; private set; }
    public bool Active { get; private set; }
    public void AddEnergy(float amount)
    {
        if (Active) return;
        Energy = Math.Min(MaximumEnergy, Energy + Math.Max(0f, amount));
    }
    public bool TryActivate()
    {
        if (Active || Energy < MaximumEnergy) return false;
        Active = true;
        Remaining = Duration;
        return true;
    }
    public void Tick(float deltaTime)
    {
        if (!Active) return;
        Remaining = Math.Max(0f, Remaining - Math.Max(0f, deltaTime));
        if (Remaining <= 0f) Reset();
    }
    public void Reset()
    {
        Active = false;
        Energy = 0f;
        Remaining = 0f;
    }
}
