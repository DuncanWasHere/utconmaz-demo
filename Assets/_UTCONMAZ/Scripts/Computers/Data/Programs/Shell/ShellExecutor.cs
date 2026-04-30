using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class ShellExecutor {
        public static ShellCommandResult Execute(
            ShellSession session,
            SecurityContext context,
            ShellNode node,
            string raw
        ) {
            return ExecuteNode(session, context, node, raw, null);
        }

        public static ShellCommandResult ExecuteScript(
            ShellSession session,
            SecurityContext context,
            string script,
            IReadOnlyDictionary<string, string> scriptVariables = null
        ) {
            return ExecuteScriptLines(session, context, script, scriptVariables, 0, string.Empty);
        }

        public static ShellCommandResult ResumeScript(
            ShellSession session,
            SecurityContext context,
            ProcessState process
        ) {
            if (process == null) {
                throw new ArgumentNullException(nameof(process));
            }

            if (!process.TryGetSuspendedScript(
                    out var scriptBody,
                    out var nextLineIndex,
                    out var rawInput,
                    out var scopedVariables
                )) {
                return ShellCommandResult.Ok();
            }

            process.ClearSuspendedScript();
            return ExecuteScriptLines(session, context, scriptBody, scopedVariables, nextLineIndex, rawInput);
        }

        private static ShellCommandResult ExecuteScriptLines(
            ShellSession session,
            SecurityContext context,
            string script,
            IReadOnlyDictionary<string, string> scriptVariables,
            int startLineIndex,
            string suspendedRawInput
        ) {
            var lines = (script ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            var last = ShellCommandResult.Ok();

            var mutableVariables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (scriptVariables != null) {
                foreach (var pair in scriptVariables) {
                    mutableVariables[pair.Key] = pair.Value;
                }
            }

            for (var i = startLineIndex; i < lines.Length; i++) {
                var originalLine = lines[i];
                var line = originalLine.Trim();

                if (string.IsNullOrWhiteSpace(line)) {
                    continue;
                }

                if (line.StartsWith("#")) {
                    continue;
                }

                var tokens = ShellTokenizer.Tokenize(line);
                var root = ShellParser.Parse(tokens);

                try {
                    last = ExecuteNode(session, context, root, line, mutableVariables);
                } catch (ShellSleepRequestException sleepRequest) {
                    if (!session.HasCurrentProcess) {
                        throw new InvalidOperationException("sleep: no current process is available to suspend.");
                    }

                    session.CurrentProcess.SuspendScript(
                        script,
                        i + 1,
                        string.IsNullOrWhiteSpace(suspendedRawInput) ? line : suspendedRawInput,
                        mutableVariables
                    );

                    session.CurrentProcess.SleepFor(sleepRequest.DurationSeconds, Time.unscaledTimeAsDouble);

                    Debug.Log(
                        "ShellExecutor: Suspended process " +
                        session.CurrentProcess.Pid +
                        " for " +
                        sleepRequest.DurationSeconds.ToString("0.###") +
                        " seconds."
                    );

                    return last;
                }
            }

            return last;
        }

        private static ShellCommandResult ExecuteNode(
            ShellSession session,
            SecurityContext context,
            ShellNode node,
            string raw,
            IReadOnlyDictionary<string, string> scopedVariables
        ) {
            switch (node) {
                case ShellCommandNode commandNode:
                    return ExecuteCommand(session, context, commandNode, raw, null, scopedVariables);

                case ShellSequenceNode sequenceNode: {
                    var left = ExecuteNode(session, context, sequenceNode.Left, raw, scopedVariables);
                    var right = ExecuteNode(session, context, sequenceNode.Right, raw, scopedVariables);
                    return CombineResults(left, right);
                }

                case ShellAndNode andNode: {
                    var leftResult = ExecuteNode(session, context, andNode.Left, raw, scopedVariables);
                    if (!leftResult.Success) {
                        return leftResult;
                    }

                    var rightResult = ExecuteNode(session, context, andNode.Right, raw, scopedVariables);
                    return CombineResults(leftResult, rightResult);
                }

                case ShellOrNode orNode: {
                    var leftResult = ExecuteNode(session, context, orNode.Left, raw, scopedVariables);
                    if (leftResult.Success) {
                        return leftResult;
                    }

                    var rightResult = ExecuteNode(session, context, orNode.Right, raw, scopedVariables);
                    return CombineResults(leftResult, rightResult);
                }

                case ShellPipelineNode pipelineNode:
                    return ExecutePipeline(session, context, pipelineNode, raw, scopedVariables);

                default:
                    throw new InvalidOperationException(
                        "Unsupported shell AST node type '" + node.GetType().Name + "'.");
            }
        }

        private static ShellCommandResult ExecutePipeline(
            ShellSession session,
            SecurityContext context,
            ShellPipelineNode pipelineNode,
            string raw,
            IReadOnlyDictionary<string, string> scopedVariables
        ) {
            var pipedInput = string.Empty;
            var last = ShellCommandResult.Ok();

            for (var i = 0; i < pipelineNode.Commands.Count; i++) {
                last = ExecuteCommand(session, context, pipelineNode.Commands[i], raw, pipedInput, scopedVariables);
                pipedInput = last.Output ?? string.Empty;
            }

            return last;
        }

        private static ShellCommandResult ExecuteCommand(
            ShellSession session,
            SecurityContext context,
            ShellCommandNode node,
            string raw,
            string pipedInput,
            IReadOnlyDictionary<string, string> inheritedScopedVariables
        ) {
            var scopedVariables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (inheritedScopedVariables != null) {
                foreach (var pair in inheritedScopedVariables) {
                    scopedVariables[pair.Key] = pair.Value;
                }
            }

            var wordIndex = 0;

            while (wordIndex < node.Words.Count &&
                   TryParseAssignment(node.Words[wordIndex], out var variableName, out var rawValue)) {
                var expandedValue = ShellExpander.ExpandWord(session, scopedVariables, rawValue);
                scopedVariables[variableName] = expandedValue;
                wordIndex++;
            }

            if (wordIndex >= node.Words.Count) {
                foreach (var pair in scopedVariables) {
                    session.SetVariable(pair.Key, pair.Value);
                }

                return ShellCommandResult.Ok();
            }

            var expandedWords = new List<string>();

            for (var i = wordIndex; i < node.Words.Count; i++) {
                expandedWords.Add(ShellExpander.ExpandWord(session, scopedVariables, node.Words[i]));
            }

            if (expandedWords.Count == 0) {
                return ShellCommandResult.Ok();
            }

            var commandName = expandedWords[0];

            if (string.Equals(commandName, "export", StringComparison.Ordinal)) {
                for (var i = 1; i < expandedWords.Count; i++) {
                    if (!TryParseAssignment(expandedWords[i], out var exportName, out var exportValue)) {
                        throw new InvalidOperationException("export: invalid assignment '" + expandedWords[i] + "'");
                    }

                    session.SetVariable(exportName, exportValue);
                }

                return ShellCommandResult.Ok();
            }

            var args = new string[expandedWords.Count - 1];
            for (var i = 1; i < expandedWords.Count; i++) {
                args[i - 1] = expandedWords[i];
            }

            var expandedRawInput = BuildExpandedRawInput(expandedWords);
            return session.ExecuteExpandedCommand(context, expandedRawInput, commandName, args, pipedInput);
        }

        private static ShellCommandResult CombineResults(ShellCommandResult left, ShellCommandResult right) {
            var leftOutput = left != null ? left.Output ?? string.Empty : string.Empty;
            var rightOutput = right != null ? right.Output ?? string.Empty : string.Empty;

            string combinedOutput;
            if (string.IsNullOrWhiteSpace(leftOutput)) {
                combinedOutput = rightOutput;
            } else if (string.IsNullOrWhiteSpace(rightOutput)) {
                combinedOutput = leftOutput;
            } else {
                combinedOutput = leftOutput + "\n" + rightOutput;
            }

            var success = right != null ? right.Success : left != null && left.Success;
            var exitCode = right != null ? right.ExitCode : left != null ? left.ExitCode : 0;
            var color = right != null && right.HasColor ? right.Color :
                left != null && left.HasColor ? left.Color : string.Empty;

            if (success) {
                return ShellCommandResult.Ok(combinedOutput, color);
            }

            return new ShellCommandResultProxy(success, exitCode, combinedOutput, color).ToCommandResult();
        }

        private static bool TryParseAssignment(string text, out string name, out string value) {
            name = string.Empty;
            value = string.Empty;

            if (string.IsNullOrWhiteSpace(text)) {
                return false;
            }

            var equalsIndex = text.IndexOf('=');
            if (equalsIndex <= 0) {
                return false;
            }

            var candidateName = text.Substring(0, equalsIndex);
            if (!IsValidVariableName(candidateName)) {
                return false;
            }

            name = candidateName;
            value = text.Substring(equalsIndex + 1);
            return true;
        }

        private static bool IsValidVariableName(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return false;
            }

            if (!(char.IsLetter(value[0]) || value[0] == '_')) {
                return false;
            }

            for (var i = 1; i < value.Length; i++) {
                if (!(char.IsLetterOrDigit(value[i]) || value[i] == '_')) {
                    return false;
                }
            }

            return true;
        }

        private static string BuildExpandedRawInput(IReadOnlyList<string> words) {
            var builder = new StringBuilder();

            for (var i = 0; i < words.Count; i++) {
                if (i > 0) {
                    builder.Append(' ');
                }

                var word = words[i] ?? string.Empty;
                var needsQuotes = word.IndexOf(' ') >= 0;

                if (needsQuotes) {
                    builder.Append('"');
                }

                builder.Append(word);

                if (needsQuotes) {
                    builder.Append('"');
                }
            }

            return builder.ToString();
        }

        private sealed class ShellCommandResultProxy {
            private readonly string color;
            private readonly int exitCode;
            private readonly string output;
            private readonly bool success;

            public ShellCommandResultProxy(bool success, int exitCode, string output, string color) {
                this.success = success;
                this.exitCode = exitCode;
                this.output = output ?? string.Empty;
                this.color = color ?? string.Empty;
            }

            public ShellCommandResult ToCommandResult() {
                return success
                    ? ShellCommandResult.Ok(output, color)
                    : ShellCommandResult.Error(output, exitCode, color);
            }
        }
    }
}