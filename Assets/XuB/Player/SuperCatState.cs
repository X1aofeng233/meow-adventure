using System;

namespace CatAdventure.XuB
{
// Pure state, kept independent of rendering and keyboard input for deterministic checks.
public sealed class SuperCatState
{
    public const float Duration = 15f;
    public const float MaximumEnergy = 100f;
    public float Energy { get; private set; }
    public float Remaining { get; private set; }
    public bool Active { get; private set; }
    /// <summary>v1.5 Q05 三件：超级猫咪 15 → 20 秒。默认 15。</summary>
    public float activationDuration = Duration;
    public void AddEnergy(float amount)
    {
        if (Active) return;
        Energy = Math.Min(MaximumEnergy, Energy + Math.Max(0f, amount));
    }
    public bool TryActivate()
    {
        if (Active || Energy < MaximumEnergy) return false;
        Active = true;
        Remaining = activationDuration > 0f ? activationDuration : Duration;
        return true;
    }
    public void Tick(float deltaTime)
    {
        if (!Active) return;
        Remaining = Math.Max(0f, Remaining - Math.Max(0f, deltaTime));
        if (Remaining <= 0f) Reset();
    }
    public void Spend25(){Energy=Math.Max(0,Energy-25);}
    public void Spend(float cost){Energy=Math.Max(0f,Energy-Math.Max(0f,cost));}
    public void Reset()
    {
        Active = false;
        Energy = 0f;
        Remaining = 0f;
    }
}
}
