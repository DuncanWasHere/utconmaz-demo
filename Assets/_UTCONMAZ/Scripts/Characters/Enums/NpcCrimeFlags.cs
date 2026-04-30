using System;

namespace Utconmaz.Characters {
    [Flags]
    public enum NPCCrimeFlags {
        None = 0,
        Stealing = 1 << 0,
        Trespassing = 1 << 1,
        Intrusion = 1 << 2,
        Assault = 1 << 3,
        Murder = 1 << 4,
        Scripted = 1 << 5
    }
}
