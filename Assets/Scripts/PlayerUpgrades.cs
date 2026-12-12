using System;
using UnityEngine;

public static class PlayerUpgrades
{
    public enum Upgrade { Roll, Damage, Speed, RollPulse, HealingCombo }

    private static readonly bool[] purchased = new bool[(int)Upgrade.HealingCombo + 1];
    public static int Gold { get; private set; }
    public static event Action Changed;

    public static bool Has(Upgrade upgrade) => purchased[(int)upgrade];

    public static void CollectGold()
    {
        Gold++;
        Changed?.Invoke();
    }

    public static bool Buy(Upgrade upgrade, int price)
    {
        if (Has(upgrade) || Gold < price)
            return false;

        Gold -= price;
        purchased[(int)upgrade] = true;
        Changed?.Invoke();
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        Changed = null;
        Reset();
    }

    public static void Reset()
    {
        Gold = 0;
        Array.Clear(purchased, 0, purchased.Length);
        Changed?.Invoke();
    }
}
