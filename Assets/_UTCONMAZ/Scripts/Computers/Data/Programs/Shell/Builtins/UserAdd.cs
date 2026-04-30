using System;
using UnityEngine;

namespace Utconmaz.Computers {
    public sealed class UserAddBuiltin : IShellBuiltin {
        public string Name => "useradd";
        public string HelpText => "useradd [-a] LOGIN PASSWORD";

        public ShellCommandResult Execute(ShellExecutionContext context) {
            bool administrator = false;
            int argumentIndex = 0;

            if (context.Arguments.Length > 0 &&
                string.Equals(context.Arguments[0], "-a", StringComparison.Ordinal)) {
                administrator = true;
                argumentIndex = 1;
            }

            if (context.Arguments.Length - argumentIndex < 2) {
                return Programtilities.UsageError(Name, "useradd [-a] LOGIN PASSWORD");
            }

            ComputerDeviceState localDeviceState = context.Shell.LocalDeviceState;
            UserAccountState invokingAccount = GetCurrentAccount(context.Shell);

            if (!invokingAccount.Administrator && !context.Shell.SecurityContext.Elevated) {
                return Programtilities.Error(Name, "permission denied");
            }

            string userName = UserAccountState.NormalizePrincipal(context.Arguments[argumentIndex]);
            string password = context.Arguments[argumentIndex + 1];

            if (string.IsNullOrWhiteSpace(userName)) {
                return Programtilities.Error(Name, "invalid user name");
            }

            if (string.Equals(userName, "root", StringComparison.Ordinal)) {
                return Programtilities.Error(Name, "cannot create a non-system root account");
            }

            if (localDeviceState.Security.TryGetAccount(userName, out _)) {
                return Programtilities.Error(Name, "user '" + userName + "' already exists");
            }

            UserAccount user = ScriptableObject.CreateInstance<UserAccount>();
            user.name = userName;
            user.username = userName;
            user.password = password;
            user.allowRemoteLogin = true;

            if (administrator) {
                user.groups.Add(UserAccountState.SudoersGroupName);
            }

            UserAccountState newAccount = new UserAccountState(
                localDeviceState.Id,
                user,
                false,
                administrator,
                true,
                user.groups
            );

            localDeviceState.Security.AddAccount(newAccount);

            for (int i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                StorageDeviceState storage = localDeviceState.StorageDevices[i];
                storage.AddValidAccountId(newAccount.Id);
                storage.EnsureDefaultHomeLayout(newAccount.Id, newAccount.UserName);
            }

            return ShellCommandResult.Ok("Created user '" + userName + "'.");
        }

        private static UserAccountState GetCurrentAccount(ShellSession shell) {
            if (!shell.LocalDeviceState.Security.TryGetAccount(shell.AuthenticatedUserName, out UserAccountState account)) {
                throw new InvalidOperationException(
                    "useradd: current shell user '" + shell.AuthenticatedUserName + "' does not exist on this device."
                );
            }

            return account;
        }
    }
}
