using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utconmaz.Computers {
    [RequireComponent(typeof(UIDocument))]
    public sealed class LoginMenuController : ComputerScreen {
        public enum LoginStage {
            AccountSelect,
            Password,
            CreateAccount
        }

        [Header("Templates")] [Tooltip("UXML template used for each account row in the account list.")]
        public VisualTreeAsset accountListItemTemplate;

        private readonly List<UserAccountState> availableAccounts = new();

        private ListView accountList;

        private VisualElement accountSelectStage;
        private VisualElement activeUserIcon;
        private Label activeUserNameLabel;

        private VisualElement activeUserPanel;
        private TextField confirmPasswordField;
        private Button createAccountBackButton;
        private VisualElement createAccountStage;
        private Button createAccountSubmitButton;
        private LoginStage currentStage = LoginStage.AccountSelect;

        private UIDocument document;
        private bool initialized;
        private TextField newPasswordField;
        private TextField newUsernameField;

        private Button openCreateAccountButton;
        private Button passwordBackButton;

        private TextField passwordField;
        private VisualElement passwordStage;

        private UserAccountState selectedAccount;
        private Button shutdownButton;
        private Button submitButton;

        private void OnEnable() {
            document = GetComponent<UIDocument>();
            document.visualTreeAsset = menuAsset;

            var root = document.rootVisualElement;

            accountSelectStage = root.Q<VisualElement>("login-stage-account-select");
            passwordStage = root.Q<VisualElement>("login-stage-password");
            createAccountStage = root.Q<VisualElement>("login-stage-create-account");

            accountList = root.Q<ListView>("login-account-list");

            openCreateAccountButton = root.Q<Button>("login-open-create-account");
            passwordBackButton = root.Q<Button>("login-password-back");
            createAccountBackButton = root.Q<Button>("login-create-account-back");
            submitButton = root.Q<Button>("login-submit");
            createAccountSubmitButton = root.Q<Button>("login-create-account-submit");
            shutdownButton = root.Q<Button>("login-shutdown");

            activeUserPanel = root.Q<VisualElement>("login-user-hero");
            activeUserIcon = root.Q<VisualElement>("login-active-user-icon");
            activeUserNameLabel = root.Q<Label>("login-active-user-name");

            passwordField = root.Q<TextField>("login-password");
            newUsernameField = root.Q<TextField>("login-new-username");
            newPasswordField = root.Q<TextField>("login-new-password");
            confirmPasswordField = root.Q<TextField>("login-confirm-password");

            passwordField.isPasswordField = true;
            newPasswordField.isPasswordField = true;
            confirmPasswordField.isPasswordField = true;

            ConfigureTextField(passwordField);
            ConfigureTextField(newUsernameField);
            ConfigureTextField(newPasswordField);
            ConfigureTextField(confirmPasswordField);

            ConfigureAccountList();
            RegisterCallbacks();

            initialized = true;
            ApplyAll();
        }

        private void OnDisable() {
            StopRuntime();
        }

        private void StopRuntime() {
            if (!initialized) {
                return;
            }

            UnregisterCallbacks();
            availableAccounts.Clear();
            selectedAccount = null;
            initialized = false;
        }

        private void ConfigureAccountList() {
            accountList.selectionType = SelectionType.None;
            accountList.fixedItemHeight = 48;
            accountList.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            accountList.makeItem = MakeAccountListItem;
            accountList.bindItem = BindAccountListItem;
            accountList.unbindItem = UnbindAccountListItem;
        }

        private void ConfigureTextField(TextField field) {
            if (field == null) {
                return;
            }

            field.isDelayed = false;
            field.multiline = false;
        }

        private VisualElement MakeAccountListItem() {
            VisualElement row = accountListItemTemplate.CloneTree();

            var view = new AccountListItemView {
                icon = row.Q<VisualElement>("login-account-item-icon"),
                name = row.Q<Label>("login-account-item-name"),
                openButton = row.Q<Button>("login-account-item-open")
            };

            view.openButton.clicked += () => { ShowPasswordStageForAccount(view.account); };

            row.userData = view;
            return row;
        }

        private void BindAccountListItem(VisualElement element, int index) {
            var view = (AccountListItemView)element.userData;
            var account = availableAccounts[index];

            view.account = account;
            view.name.text = account.UserName;
            view.icon.style.backgroundImage = account.Account != null && account.Account.icon != null
                ? new StyleBackground(account.Account.icon)
                : StyleKeyword.Null;
        }

        private void UnbindAccountListItem(VisualElement element, int index) {
            var view = (AccountListItemView)element.userData;
            view.account = null;
            view.name.text = string.Empty;
            view.icon.style.backgroundImage = StyleKeyword.Null;
        }

        private void RegisterCallbacks() {
            openCreateAccountButton.clicked += OpenCreateAccountStage;
            passwordBackButton.clicked += OpenAccountSelectStage;
            createAccountBackButton.clicked += OpenAccountSelectStage;
            submitButton.clicked += TryLogin;
            createAccountSubmitButton.clicked += TryCreateAccount;
            shutdownButton.clicked += Shutdown;

            passwordField.RegisterCallback<KeyDownEvent>(OnPasswordFieldKeyDown, TrickleDown.TrickleDown);
            newUsernameField.RegisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
            newPasswordField.RegisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
            confirmPasswordField.RegisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
        }

        private void UnregisterCallbacks() {
            openCreateAccountButton.clicked -= OpenCreateAccountStage;
            passwordBackButton.clicked -= OpenAccountSelectStage;
            createAccountBackButton.clicked -= OpenAccountSelectStage;
            submitButton.clicked -= TryLogin;
            createAccountSubmitButton.clicked -= TryCreateAccount;
            shutdownButton.clicked -= Shutdown;

            passwordField.UnregisterCallback<KeyDownEvent>(OnPasswordFieldKeyDown, TrickleDown.TrickleDown);
            newUsernameField.UnregisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
            newPasswordField.UnregisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
            confirmPasswordField.UnregisterCallback<KeyDownEvent>(OnCreateAccountFieldKeyDown, TrickleDown.TrickleDown);
        }

        private void ApplyAll() {
            RestoreInteractiveState();

            if (Application.isPlaying) {
                if (TryHandleSystemIntegrityFailure()) {
                    return;
                }

                RebuildAccounts();
            } else {
                availableAccounts.Clear();
                selectedAccount = null;
            }

            RefreshAccountList();
            RefreshSelectedAccount();
            ApplyStageState(currentStage);
        }

        private void RebuildAccounts() {
            availableAccounts.Clear();
            selectedAccount = null;

            var accounts = computer.DeviceState.Security.Accounts;

            for (var i = 0; i < accounts.Count; i++) {
                var account = accounts[i];

                if (!account.AllowInteractiveLogin || account.Disabled) {
                    continue;
                }

                availableAccounts.Add(account);
            }

            if (availableAccounts.Count > 0) {
                selectedAccount = availableAccounts[0];
            }
        }

        private void RefreshAccountList() {
            accountList.itemsSource = availableAccounts;
            accountList.Rebuild();
        }

        public void ShowStage(LoginStage stage) {
            currentStage = stage;
            ApplyStageState(currentStage);
        }

        public void ShowPasswordStageForAccount(UserAccountState accountState) {
            if (TryHandleSystemIntegrityFailure()) {
                return;
            }

            selectedAccount = accountState;
            RefreshSelectedAccount();

            if (!AccountRequiresPassword(selectedAccount)) {
                TryLoginWithoutPassword();
                return;
            }

            ShowStage(LoginStage.Password);
            passwordField.value = string.Empty;
            passwordField.Focus();
            passwordField.SelectAll();
        }

        public void ShowPasswordStageForUsername(string username) {
            if (TryHandleSystemIntegrityFailure()) {
                return;
            }

            SelectAccountByName(username);

            if (!AccountRequiresPassword(selectedAccount)) {
                TryLoginWithoutPassword();
                return;
            }

            ShowStage(LoginStage.Password);
            passwordField.value = string.Empty;
            passwordField.Focus();
            passwordField.SelectAll();
        }

        private void OpenAccountSelectStage() {
            ShowStage(LoginStage.AccountSelect);
        }

        private void OpenCreateAccountStage() {
            ShowStage(LoginStage.CreateAccount);
        }

        private void ApplyStageState(LoginStage stage) {
            accountSelectStage.EnableInClassList("login-stage-active", stage == LoginStage.AccountSelect);
            passwordStage.EnableInClassList("login-stage-active", stage == LoginStage.Password);
            createAccountStage.EnableInClassList("login-stage-active", stage == LoginStage.CreateAccount);
        }

        private void SelectAccountByName(string userName) {
            var normalizedUserName = UserAccountState.NormalizePrincipal(userName);

            for (var i = 0; i < availableAccounts.Count; i++) {
                var account = availableAccounts[i];

                if (!string.Equals(account.UserName, normalizedUserName, StringComparison.Ordinal)) {
                    continue;
                }

                selectedAccount = account;
                RefreshSelectedAccount();
                return;
            }

            Debug.LogError("LoginMenuController: Could not find an account matching username '" + userName + "'.",
                this);
            throw new InvalidOperationException("LoginMenuController could not resolve the selected account '" +
                                                userName + "'.");
        }

        private void RefreshSelectedAccount() {
            var hasSelectedAccount = selectedAccount != null;

            activeUserPanel.style.display = hasSelectedAccount ? DisplayStyle.Flex : DisplayStyle.None;
            activeUserNameLabel.text = hasSelectedAccount ? selectedAccount.UserName : "USER";
            activeUserIcon.style.backgroundImage = hasSelectedAccount && selectedAccount.Account != null &&
                                                   selectedAccount.Account.icon != null
                ? new StyleBackground(selectedAccount.Account.icon)
                : StyleKeyword.Null;
        }

        private void OnPasswordFieldKeyDown(KeyDownEvent evt) {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) {
                return;
            }

            evt.StopImmediatePropagation();
            evt.StopPropagation();
            passwordField.focusController?.IgnoreEvent(evt);

            passwordField.Blur();
            passwordField.schedule.Execute(TryLogin);
        }

        private void OnCreateAccountFieldKeyDown(KeyDownEvent evt) {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) {
                return;
            }

            evt.StopImmediatePropagation();
            evt.StopPropagation();
            ((VisualElement)evt.currentTarget).focusController?.IgnoreEvent(evt);

            ((TextField)evt.currentTarget).Blur();
            ((TextField)evt.currentTarget).schedule.Execute(TryCreateAccount);
        }

        private void TryLogin() {
            if (TryHandleSystemIntegrityFailure()) {
                return;
            }

            if (selectedAccount == null) {
                Debug.LogWarning("LoginMenuController: Login failed because no account is selected.", this);
                return;
            }

            var enteredPassword = passwordField.value ?? string.Empty;
            var localDeviceState = computer.DeviceState;

            try {
                localDeviceState.Security.VerifyCredentials(selectedAccount.UserName, enteredPassword,
                    SessionOrigin.Local);

                var session = localDeviceState.Security.CreateSessionForAccount(
                    selectedAccount,
                    SessionOrigin.Local,
                    -1
                );

                computer.DeviceState.SetActiveSession(session);
                computer.OnLoginSucceeded();
                enabled = false;
            } catch (Exception exception) {
                Debug.LogWarning(
                    "LoginMenuController: Login failed for '" + selectedAccount.UserName + "'. " + exception.Message,
                    this
                );

                passwordField.Focus();
                passwordField.SelectAll();
            }
        }

        private void TryLoginWithoutPassword() {
            if (TryHandleSystemIntegrityFailure()) {
                return;
            }

            if (selectedAccount == null) {
                Debug.LogWarning("LoginMenuController: Automatic login failed because no account is selected.", this);
                ShowStage(LoginStage.AccountSelect);
                return;
            }

            var localDeviceState = computer.DeviceState;

            try {
                var session = localDeviceState.Security.CreateSessionForAccount(
                    selectedAccount,
                    SessionOrigin.Local,
                    -1
                );

                computer.DeviceState.SetActiveSession(session);
                computer.OnLoginSucceeded();
                enabled = false;
            } catch (Exception exception) {
                Debug.LogWarning(
                    "LoginMenuController: Automatic login failed for '" + selectedAccount.UserName + "'. " +
                    exception.Message,
                    this
                );

                ShowStage(LoginStage.AccountSelect);
            }
        }

        private static bool AccountRequiresPassword(UserAccountState accountState) {
            if (accountState == null) {
                return false;
            }

            return !string.IsNullOrEmpty(accountState.PasswordToken);
        }

        private void TryCreateAccount() {
            if (TryHandleSystemIntegrityFailure()) {
                return;
            }

            var normalizedUserName = UserAccountState.NormalizePrincipal(newUsernameField.value);
            var password = newPasswordField.value ?? string.Empty;
            var confirmedPassword = confirmPasswordField.value ?? string.Empty;
            var localDeviceState = computer.DeviceState;

            if (string.IsNullOrWhiteSpace(normalizedUserName)) {
                Debug.LogWarning("LoginMenuController: Create-account failed. Username cannot be blank.", this);
                newUsernameField.Focus();
                return;
            }

            if (!string.Equals(password, confirmedPassword, StringComparison.Ordinal)) {
                Debug.LogWarning("LoginMenuController: Create-account failed. Passwords do not match.", this);
                confirmPasswordField.Focus();
                confirmPasswordField.SelectAll();
                return;
            }

            if (localDeviceState.Security.TryGetAccount(normalizedUserName, out _)) {
                Debug.LogWarning(
                    "LoginMenuController: Create-account failed. User '" + normalizedUserName + "' already exists.",
                    this);
                newUsernameField.Focus();
                newUsernameField.SelectAll();
                return;
            }

            try {
                var newAccount = new UserAccountState(
                    UserAccountState.BuildAccountId(localDeviceState.Id, normalizedUserName),
                    normalizedUserName,
                    password,
                    false,
                    false,
                    true,
                    true,
                    Array.Empty<string>()
                );

                localDeviceState.Security.AddAccount(newAccount);

                for (var i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                    var storage = localDeviceState.StorageDevices[i];
                    storage.AddValidAccountId(newAccount.Id);
                    computer.DeviceState.GetPrimaryStorageDeviceOrThrow().EnsureDefaultHomeLayout(newAccount.Id, newAccount.UserName);
                }

                RebuildAccounts();
                RefreshAccountList();

                newUsernameField.value = string.Empty;
                newPasswordField.value = string.Empty;
                confirmPasswordField.value = string.Empty;

                selectedAccount = newAccount;
                RefreshSelectedAccount();

                var session = localDeviceState.Security.CreateSessionForAccount(
                    newAccount,
                    SessionOrigin.Local,
                    -1
                );

                computer.DeviceState.SetActiveSession(session);
                computer.OnLoginSucceeded();
                enabled = false;
            } catch (Exception exception) {
                Debug.LogWarning(
                    "LoginMenuController: Create-account failed for '" + normalizedUserName + "'. " + exception.Message,
                    this
                );
            }
        }

        private void Shutdown() {
            computer.PowerOff();
            enabled = false;
        }

        private bool TryHandleSystemIntegrityFailure() {
            if (!computer.DeviceState.GetPrimaryStorageDeviceOrThrow().CanStartShellSystem()) {
                availableAccounts.Clear();
                selectedAccount = null;

                accountList.itemsSource = availableAccounts;
                accountList.Rebuild();
                accountList.SetEnabled(false);

                openCreateAccountButton.SetEnabled(false);
                passwordBackButton.SetEnabled(false);
                createAccountBackButton.SetEnabled(false);
                submitButton.SetEnabled(false);
                createAccountSubmitButton.SetEnabled(false);
                passwordField.SetEnabled(false);
                newUsernameField.SetEnabled(false);
                newPasswordField.SetEnabled(false);
                confirmPasswordField.SetEnabled(false);

                activeUserPanel.style.display = DisplayStyle.Flex;
                activeUserNameLabel.text = "SYSTEM FAILURE\n";
                activeUserIcon.style.backgroundImage = StyleKeyword.Null;

                ShowStage(LoginStage.AccountSelect);

                Debug.LogError(
                    "LoginMenuController: Shell integrity check failed for computer '" + computer.name + "'.",
                    this
                );

                return true;
            }

            return false;
        }

        private void RestoreInteractiveState() {
            accountList.SetEnabled(true);

            openCreateAccountButton.SetEnabled(true);
            passwordBackButton.SetEnabled(true);
            createAccountBackButton.SetEnabled(true);
            submitButton.SetEnabled(true);
            createAccountSubmitButton.SetEnabled(true);
            passwordField.SetEnabled(true);
            newUsernameField.SetEnabled(true);
            newPasswordField.SetEnabled(true);
            confirmPasswordField.SetEnabled(true);
        }

        private sealed class AccountListItemView {
            public UserAccountState account;
            public VisualElement icon;
            public Label name;
            public Button openButton;
        }
    }
}
