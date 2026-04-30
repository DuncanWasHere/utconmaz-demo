using UnityEngine;

namespace Utconmaz.Computers {
    public interface IInteractiveTerminalProgram {
        void OnKeyDown(KeyCode keyCode, bool ctrl, bool shift, bool alt);
    }
}
