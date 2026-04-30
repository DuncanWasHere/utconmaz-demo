using System;

namespace Utconmaz.Characters {
    [Flags]
    public enum NpcAiPackageFlags {
        None = 0,
        MustComplete = 1 << 0,
        MustReachLocation = 1 << 1,
        ContinueIfPlayerNear = 1 << 2,
        OncePerDay = 1 << 3,
        AlwaysRun = 1 << 4,
        AlwaysSneak = 1 << 5,
        AllowSwimming = 1 << 6,
        AllowFalls = 1 << 7,
        OffersServices = 1 << 8,
        NoIdleAnimations = 1 << 9,
        HeadTrackingOff = 1 << 10,
        NoCombatAlert = 1 << 11,
        WeaponDrawn = 1 << 12,
        WeaponsUnequipped = 1 << 13,
        PretendInCombat = 1 << 14,
        ContinueDuringCombat = 1 << 15,
        DefensiveCombat = 1 << 16
    }
}
