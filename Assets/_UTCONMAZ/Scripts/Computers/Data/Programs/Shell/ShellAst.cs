using System;
using System.Collections.Generic;

namespace Utconmaz.Computers {
    public abstract class ShellNode { }

    public sealed class ShellCommandNode : ShellNode {
        public ShellCommandNode(IReadOnlyList<string> words) {
            Words = words ?? throw new ArgumentNullException(nameof(words));
        }

        public IReadOnlyList<string> Words { get; }
    }

    public sealed class ShellSequenceNode : ShellNode {
        public ShellSequenceNode(ShellNode left, ShellNode right) {
            Left = left ?? throw new ArgumentNullException(nameof(left));
            Right = right ?? throw new ArgumentNullException(nameof(right));
        }

        public ShellNode Left { get; }
        public ShellNode Right { get; }
    }

    public sealed class ShellAndNode : ShellNode {
        public ShellAndNode(ShellNode left, ShellNode right) {
            Left = left ?? throw new ArgumentNullException(nameof(left));
            Right = right ?? throw new ArgumentNullException(nameof(right));
        }

        public ShellNode Left { get; }
        public ShellNode Right { get; }
    }

    public sealed class ShellOrNode : ShellNode {
        public ShellOrNode(ShellNode left, ShellNode right) {
            Left = left ?? throw new ArgumentNullException(nameof(left));
            Right = right ?? throw new ArgumentNullException(nameof(right));
        }

        public ShellNode Left { get; }
        public ShellNode Right { get; }
    }

    public sealed class ShellPipelineNode : ShellNode {
        public ShellPipelineNode(IReadOnlyList<ShellCommandNode> commands) {
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        public IReadOnlyList<ShellCommandNode> Commands { get; }
    }
}