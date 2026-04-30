using System;

namespace Utconmaz.Computers {
    public sealed class WebBrowserPageContext {
        public WebBrowserPageContext(WebBrowserProgramInstance program, WebBrowserDocument document) {
            Program = program ?? throw new ArgumentNullException(nameof(program));
            Document = document ?? throw new ArgumentNullException(nameof(document));
        }

        public WebBrowserProgramInstance Program { get; }
        public WebBrowserDocument Document { get; }

        public string CurrentAddress => Document.Address.ToString();
        public string CurrentPath => Document.Address.Path;
        public string CurrentHost => Document.Address.HostName;
        public string CurrentTitle => Document.Title;

        public WebBrowserNavigationResult Navigate(string address) {
            return Program.WebBrowserClient.Navigate(address);
        }

        public WebBrowserNavigationResult Navigate(WebBrowserAddress address) {
            return Program.WebBrowserClient.Navigate(address);
        }
    }
}