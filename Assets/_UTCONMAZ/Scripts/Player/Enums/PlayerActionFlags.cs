using System;

namespace Utconmaz.Player {
    [Flags]
    public enum PlayerActionFlags {
        None = 0,

        Movement = 1 << 0,
        Looking = 1 << 1,
        Jumping = 1 << 2,
        Running = 1 << 3,
        Sneaking = 1 << 4,
        Readying = 1 << 5,
        Attacking = 1 << 6,
        Aiming = 1 << 7,
        Interacting = 1 << 8,
        Inventory = 1 << 9,
        Waiting = 1 << 10,
        Sleeping = 1 << 11
    }
}