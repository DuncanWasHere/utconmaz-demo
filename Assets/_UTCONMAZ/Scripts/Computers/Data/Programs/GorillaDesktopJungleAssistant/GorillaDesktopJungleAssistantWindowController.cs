using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    public sealed class GorillaDesktopJungleAssistantWindowController {
        private Label adminStatusLabel;
        private GorillaDesktopJungleAssistantProgramInstance _program;
        private Button closeHintButton;
        private VisualElement heroImage;
        private Button installButton;
        private Button jungleButton;
        private Label outputLabel;

        private VisualElement root;
        private Label subtitleLabel;
        private Label titleLabel;

        public void Initialize(VisualElement rootElement,
            GorillaDesktopJungleAssistantProgramInstance programInstance) {
            root = rootElement ?? throw new ArgumentNullException(nameof(rootElement));
            _program = programInstance ?? throw new ArgumentNullException(nameof(programInstance));

            titleLabel = root.Q<Label>("gorilla-title");
            subtitleLabel = root.Q<Label>("gorilla-subtitle");
            heroImage = root.Q<VisualElement>("gorilla-hero-image");
            adminStatusLabel = root.Q<Label>("gorilla-admin-status");
            outputLabel = root.Q<Label>("gorilla-output");
            installButton = root.Q<Button>("gorilla-install-button");
            jungleButton = root.Q<Button>("gorilla-jungle-button");
            closeHintButton = root.Q<Button>("gorilla-close-hint-button");

            if (titleLabel == null ||
                subtitleLabel == null ||
                heroImage == null ||
                adminStatusLabel == null ||
                outputLabel == null ||
                installButton == null ||
                jungleButton == null ||
                closeHintButton == null) {
                Debug.LogError(
                    "GorillaDesktopJungleAssistantWindowController: Window UXML is missing required elements.");
                throw new InvalidOperationException(
                    "Gorilla Desktop Jungle Assistant window UXML is missing required elements.");
            }

            outputLabel.enableRichText = false;

            installButton.clicked += OnInstallClicked;
            jungleButton.clicked += OnJungleClicked;
            closeHintButton.clicked += OnCloseHintClicked;

            titleLabel.text = "GORILLA DESKTOP JUNGLE ASSISTANT 2004";
            subtitleLabel.text =
                "official ADA OS desktop fun companion / smart jungle helper / premium ape integration";
            heroImage.style.backgroundImage = StyleKeyword.Null;

            RefreshAdminState();
            ShowWelcomeText();
        }

        private void RefreshAdminState() {
            if (_program.HasAdministrativeRights()) {
                adminStatusLabel.text = "ADA OS privilege level: ADMINISTRATOR READY";
                installButton.text = "INSTALL FULL JUNGLE EDITION";
            } else {
                adminStatusLabel.text = "ADA OS privilege level: LIMITED USER";
                installButton.text = "INSTALL (ADMIN RIGHTS REQUIRED)";
            }
        }

        private void ShowWelcomeText() {
            outputLabel.text =
                "welcome to the official Gorilla Desktop Jungle Assistant setup wizard.\n" +
                "\n" +
                "this assistant adds jokes, jungle energy, startup friendliness,\n" +
                "desktop helper features and premium ADA OS integration.\n" +
                "\n" +
                "recommended action:\n" +
                "click INSTALL FULL JUNGLE EDITION now.";
        }

        private void OnInstallClicked() {
            RefreshAdminState();

            var installed = _program.RunInstaller(out var statusMessage);
            outputLabel.text = statusMessage;

            if (!installed) {
                return;
            }

            adminStatusLabel.text = "ADA OS privilege level: INSTALL COMPLETE";
            installButton.SetEnabled(false);
            jungleButton.SetEnabled(false);
        }

        private void OnJungleClicked() {
            outputLabel.text =
                "WELCOME TO THE JUNGLE !!!\n" +
                "\n" +
                "gorilla helper says:\n" +
                "\"your ADA OS machine is now ready for maximum jungle fun\"\n" +
                "\n" +
                "tip: full desktop integration works best with administrator access.";
        }

        private void OnCloseHintClicked() {
            outputLabel.text =
                "setup reminder:\n" +
                "for complete ADA OS desktop integration,\n" +
                "run this installer with sudo before pressing INSTALL.";
        }
    }
}