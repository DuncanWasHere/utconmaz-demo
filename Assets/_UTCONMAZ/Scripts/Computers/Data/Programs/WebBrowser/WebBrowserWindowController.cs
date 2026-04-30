using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Utconmaz.Computers {
    public sealed class WebBrowserWindowController {
        private const string LegacyLinkPrefix = "link:";
        private const string LegacyDownloadPrefix = "download:";
        private const int LoadingTickMilliseconds = 33;
        private const int InitialRevealHeightPixels = 20;

        private readonly List<string> history = new();
        private TextField addressField;
        private VisualElement addressTextInput;

        private WebBrowserProgramInstance _program;
        private Button backButton;

        private string currentAddressText = string.Empty;

        private WebBrowserDocument currentDocument;
        private Button goButton;
        private int historyIndex = -1;
        private VisualElement pageHost;
        private ScrollView pageScroll;
        private WebBrowserDocument pendingDocument;
        private float pendingDurationSeconds;
        private List<string> pendingLoadingLines = new();

        private PendingOperation pendingOperation = PendingOperation.None;
        private VisualElement pendingRevealContent;
        private float pendingRevealHeight = -1f;

        private VisualElement pendingRevealViewport;
        private float pendingStartedAt;
        private IVisualElementScheduledItem pendingTicker;

        private VisualElement root;
        private Label statusLabel;
        private bool suppressAddressValueChanged;
        private Label titleLabel;

        public void Initialize(VisualElement rootElement, WebBrowserProgramInstance programInstance) {
            _program = programInstance ?? throw new ArgumentNullException(nameof(programInstance));
            root = rootElement ?? throw new ArgumentNullException(nameof(rootElement));

            titleLabel = root.Q<Label>("browser-title");
            backButton = root.Q<Button>("browser-back");
            addressField = root.Q<TextField>("browser-address");
            goButton = root.Q<Button>("browser-go");
            statusLabel = root.Q<Label>("browser-status");
            pageScroll = root.Q<ScrollView>("browser-page-scroll");
            pageHost = root.Q<VisualElement>("browser-page-host");
            addressTextInput = addressField != null ? addressField.Q(className: TextField.textInputUssName) : null;

            if (titleLabel == null || backButton == null || addressField == null || goButton == null ||
                statusLabel == null || pageScroll == null || pageHost == null) {
                Debug.LogError(
                    "WebBrowserWindowController: Browser UXML is missing one or more required named elements."
                );
                throw new InvalidOperationException("Browser window UXML is missing required elements.");
            }

            addressField.isDelayed = true;
            addressField.multiline = false;

            backButton.clicked += NavigateBack;
            goButton.clicked += NavigateFromAddressBar;
            addressField.RegisterValueChangedCallback(OnAddressValueChanged);

            if (addressTextInput != null) {
                addressTextInput.RegisterCallback<KeyDownEvent>(OnAddressKeyDown, TrickleDown.TrickleDown);
            } else {
                addressField.RegisterCallback<KeyDownEvent>(OnAddressKeyDown, TrickleDown.TrickleDown);
            }

            SetAddressValue(string.Empty);
            SetStatus("ENTER ADDRESS.");
            UpdateNavigationButtons();
            RenderBlankPage();
        }

        public void Dispose() {
            CancelPendingOperation();
            StopPageAudio();
            pageHost.Clear();
        }

        private void OnAddressValueChanged(ChangeEvent<string> evt) {
            if (suppressAddressValueChanged) {
                return;
            }

            currentAddressText = evt.newValue ?? string.Empty;
        }

        private void OnAddressKeyDown(KeyDownEvent evt) {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) {
                return;
            }

            evt.StopImmediatePropagation();
            evt.StopPropagation();
            addressField.focusController?.IgnoreEvent(evt);

            currentAddressText = addressField.text ?? addressField.value ?? string.Empty;

            addressField.Blur();
            addressField.schedule.Execute(NavigateFromAddressBar);
        }

        private void NavigateFromAddressBar() {
            string submittedAddress = addressField.text ?? currentAddressText ?? string.Empty;
            NavigateTo(submittedAddress, true);
        }

        private void NavigateBack() {
            if (historyIndex <= 0) {
                return;
            }

            historyIndex--;
            NavigateTo(history[historyIndex], false);
        }

        private void NavigateTo(string addressText, bool pushHistory) {
            string resolvedAddress = ResolveAddressText(addressText);

            WebBrowserNavigationResult result;
            try {
                result = _program.WebBrowserClient.Navigate(resolvedAddress);
            } catch (Exception exception) {
                Debug.LogError(
                    "WebBrowserWindowController: Failed to navigate to '" + resolvedAddress + "'. " + exception.Message
                );
                StopPageAudio();
                RenderErrorPage("INVALID ADDRESS", exception.Message);
                SetStatus("INVALID ADDRESS.");
                return;
            }

            if (!result.Success || result.Document == null) {
                string message = string.IsNullOrWhiteSpace(result.Message) ? "Navigation failed." : result.Message;
                StopPageAudio();
                RenderErrorPage(result.Status.ToUpperInvariant(), message);
                SetStatus("ERROR: " + result.Status.ToUpperInvariant());
                return;
            }

            if (pushHistory) {
                if (historyIndex < history.Count - 1) {
                    history.RemoveRange(historyIndex + 1, history.Count - historyIndex - 1);
                }

                history.Add(result.Document.Address.ToString());
                historyIndex = history.Count - 1;
            }

            BeginPendingNavigate(result.Document);
            UpdateNavigationButtons();
        }

        private void DownloadTarget(string targetText) {
            string resolvedAddress = ResolveAddressText(targetText);

            WebBrowserNavigationResult result;
            try {
                result = _program.WebBrowserClient.Navigate(resolvedAddress);
            } catch (Exception exception) {
                Debug.LogError(
                    "WebBrowserWindowController: Failed to download from '" + resolvedAddress + "'. " + exception.Message
                );
                SetStatus("DOWNLOAD FAILED.");
                return;
            }

            if (!result.Success || result.Document == null) {
                Debug.LogWarning(
                    "WebBrowserWindowController: Download failed for '" +
                    resolvedAddress +
                    "'. " +
                    result.Status +
                    " " +
                    result.Message
                );
                SetStatus("DOWNLOAD FAILED.");
                return;
            }

            BeginPendingDownload(result.Document);
        }

        private string ResolveAddressText(string addressText) {
            string trimmed = string.IsNullOrWhiteSpace(addressText) ? string.Empty : addressText.Trim();

            if (trimmed.Length == 0) {
                throw new InvalidOperationException("Browser address cannot be empty.");
            }

            if (string.Equals(trimmed, "http://", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "https://", StringComparison.OrdinalIgnoreCase)) {
                throw new InvalidOperationException("Browser address did not contain a host name.");
            }

            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) {
                return trimmed;
            }

            if (trimmed.StartsWith("/")) {
                if (currentDocument == null) {
                    throw new InvalidOperationException(
                        "Cannot resolve a relative browser path without a current document."
                    );
                }

                return BuildAbsoluteAddress(currentDocument.Address, trimmed);
            }

            return "http://" + trimmed;
        }

        private void BeginPendingNavigate(WebBrowserDocument document) {
            CancelPendingOperation();

            pendingDocument = document;
            pendingOperation = PendingOperation.Navigate;
            pendingDurationSeconds = Mathf.Max(0.05f, document.TransferDurationSeconds);
            pendingStartedAt = Time.unscaledTime;
            pendingLoadingLines = BuildLoadingLines(document, false);

            titleLabel.text = string.IsNullOrWhiteSpace(document.Title)
                ? document.Address.HostName
                : document.Title;

            SetAddressValue(document.Address.ToString());
            CreatePendingRevealPage(document);
            UpdateLoadingVisuals();

            pendingTicker = pageHost.schedule.Execute(UpdatePendingOperation).Every(LoadingTickMilliseconds);
        }

        private void BeginPendingDownload(WebBrowserDocument document) {
            CancelPendingOperation();

            pendingDocument = document;
            pendingOperation = PendingOperation.Download;
            pendingDurationSeconds = Mathf.Max(0.05f, document.TransferDurationSeconds);
            pendingStartedAt = Time.unscaledTime;
            pendingLoadingLines = BuildLoadingLines(document, true);

            SetStatus("DOWNLOADING...");
            UpdateLoadingVisuals();

            pendingTicker = pageHost.schedule.Execute(UpdatePendingOperation).Every(LoadingTickMilliseconds);
        }

        private void UpdatePendingOperation() {
            if (pendingDocument == null || pendingOperation == PendingOperation.None) {
                CancelPendingOperation();
                return;
            }

            float elapsed = Time.unscaledTime - pendingStartedAt;
            if (elapsed < pendingDurationSeconds) {
                UpdateLoadingVisuals();
                return;
            }

            WebBrowserDocument completedDocument = pendingDocument;
            PendingOperation completedOperation = pendingOperation;

            CancelPendingOperation();

            if (completedOperation == PendingOperation.Download) {
                try {
                    string savedPath = _program.DownloadDocument(completedDocument);
                    StorageDeviceState device = _program.RuntimeContext.SourceComputerDevice.GetPrimaryStorageDeviceOrThrow();
                    FileEntryState savedFile = device.GetFile(savedPath);

                    if (savedFile != null) {
                        _program.NotifyDownloadedFileSaved(savedFile);
                    }

                    SetStatus("DOWNLOADED · " + savedPath);
                    RenderDownloadDocument(completedDocument);
                } catch (Exception exception) {
                    Debug.LogError(
                        "WebBrowserWindowController: Download save failed for '" +
                        completedDocument.Address +
                        "'. " +
                        exception.Message
                    );
                    SetStatus("DOWNLOAD FAILED.");
                }

                return;
            }

            RenderDocumentNow(completedDocument);
        }

        private void CancelPendingOperation() {
            if (pendingTicker != null) {
                pendingTicker.Pause();
                pendingTicker = null;
            }

            pendingDocument = null;
            pendingOperation = PendingOperation.None;
            pendingLoadingLines.Clear();
            pendingDurationSeconds = 0f;
            pendingStartedAt = 0f;

            pendingRevealViewport = null;
            pendingRevealContent = null;
            pendingRevealHeight = -1f;

            pageHost.style.height = StyleKeyword.Null;
            pageHost.style.minHeight = StyleKeyword.Null;
        }

        private void UpdateLoadingVisuals() {
            if (pendingDocument == null) {
                return;
            }

            float elapsed = Mathf.Max(0f, Time.unscaledTime - pendingStartedAt);
            float progress = pendingDurationSeconds <= 0f ? 1f : Mathf.Clamp01(elapsed / pendingDurationSeconds);

            if (pendingOperation == PendingOperation.Navigate) {
                UpdatePendingRevealHeight(progress);
            } else {
                int linesToShow = Mathf.Clamp(
                    Mathf.CeilToInt(progress * pendingLoadingLines.Count),
                    1,
                    Math.Max(1, pendingLoadingLines.Count)
                );

                StringBuilder builder = new StringBuilder();

                for (int i = 0; i < linesToShow; i++) {
                    if (i > 0) {
                        builder.Append('\n');
                    }

                    builder.Append(pendingLoadingLines[i]);
                }

                RenderLoadingPage(builder.ToString());
            }

            string operation = pendingOperation == PendingOperation.Download ? "DOWNLOADING" : "LOADING";
            SetStatus(
                operation + " · " +
                FormatBytes((int)(pendingDocument.ByteCount * progress)) +
                " / " +
                FormatBytes(pendingDocument.ByteCount)
            );
        }

        private void CreatePendingRevealPage(WebBrowserDocument document) {
            pageHost.Clear();

            float viewportHeight = GetBrowserViewportHeight();
            pendingRevealHeight = Mathf.Max(InitialRevealHeightPixels, viewportHeight);

            pageHost.style.height = pendingRevealHeight;
            pageHost.style.minHeight = pendingRevealHeight;

            pendingRevealViewport = new VisualElement();
            pendingRevealViewport.name = "browser-pending-reveal-viewport";
            pendingRevealViewport.style.position = Position.Relative;
            pendingRevealViewport.style.overflow = Overflow.Hidden;
            pendingRevealViewport.style.width = Length.Percent(100);
            pendingRevealViewport.style.height = InitialRevealHeightPixels;
            pendingRevealViewport.style.minHeight = 0;
            pendingRevealViewport.style.flexGrow = 0;
            pendingRevealViewport.style.flexShrink = 0;
            pendingRevealViewport.style.alignSelf = Align.Stretch;

            pendingRevealContent = BuildDocumentVisual(document);
            pendingRevealContent.name = "browser-pending-reveal-content";
            pendingRevealContent.style.position = Position.Absolute;
            pendingRevealContent.style.left = 0;
            pendingRevealContent.style.top = 0;
            pendingRevealContent.style.right = 0;
            pendingRevealContent.style.width = Length.Percent(100);
            pendingRevealContent.style.height = pendingRevealHeight;
            pendingRevealContent.style.minHeight = pendingRevealHeight;
            pendingRevealContent.style.flexGrow = 0;
            pendingRevealContent.style.flexShrink = 0;

            pendingRevealContent.RegisterCallback<GeometryChangedEvent>(OnPendingRevealContentGeometryChanged);
            pendingRevealViewport.RegisterCallback<GeometryChangedEvent>(OnPendingRevealViewportGeometryChanged);

            pendingRevealViewport.Add(pendingRevealContent);
            pageHost.Add(pendingRevealViewport);
        }

        private float GetBrowserViewportHeight() {
            float contentViewportLayoutHeight = pageScroll.contentViewport.layout.height;
            float contentViewportResolvedHeight = pageScroll.contentViewport.resolvedStyle.height;
            float pageScrollLayoutHeight = pageScroll.layout.height;
            float pageScrollResolvedHeight = pageScroll.resolvedStyle.height;
            float pageHostLayoutHeight = pageHost.layout.height;
            float pageHostResolvedHeight = pageHost.resolvedStyle.height;

            float chosenHeight = 0f;

            if (!float.IsNaN(contentViewportLayoutHeight) && contentViewportLayoutHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, contentViewportLayoutHeight);
            }

            if (!float.IsNaN(contentViewportResolvedHeight) && contentViewportResolvedHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, contentViewportResolvedHeight);
            }

            if (!float.IsNaN(pageScrollLayoutHeight) && pageScrollLayoutHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, pageScrollLayoutHeight);
            }

            if (!float.IsNaN(pageScrollResolvedHeight) && pageScrollResolvedHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, pageScrollResolvedHeight);
            }

            if (!float.IsNaN(pageHostLayoutHeight) && pageHostLayoutHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, pageHostLayoutHeight);
            }

            if (!float.IsNaN(pageHostResolvedHeight) && pageHostResolvedHeight > 0f) {
                chosenHeight = Mathf.Max(chosenHeight, pageHostResolvedHeight);
            }

            if (chosenHeight <= 0f || float.IsNaN(chosenHeight)) {
                return 240f;
            }

            return Mathf.Ceil(chosenHeight);
        }

        private void OnPendingRevealContentGeometryChanged(GeometryChangedEvent evt) { }

        private void OnPendingRevealViewportGeometryChanged(GeometryChangedEvent evt) { }

        private void UpdatePendingRevealHeight(float progress) {
            if (pendingRevealViewport == null || pendingRevealContent == null) {
                return;
            }

            if (pendingRevealHeight <= 0f || float.IsNaN(pendingRevealHeight)) {
                return;
            }

            int targetHeight = Mathf.Clamp(
                Mathf.FloorToInt(progress * pendingRevealHeight),
                InitialRevealHeightPixels,
                Mathf.Max(InitialRevealHeightPixels, Mathf.CeilToInt(pendingRevealHeight))
            );

            pendingRevealViewport.style.height = targetHeight;
        }

        private List<string> BuildLoadingLines(WebBrowserDocument document, bool isDownload) {
            List<string> lines = new List<string>();

            lines.Add("CONNECT " + document.Address.HostName);
            lines.Add("GET " + document.Address.Path);
            lines.Add("TYPE " + document.ContentType.ToUpperInvariant());
            lines.Add("SIZE " + FormatBytes(document.ByteCount));

            if (document.EstimatedBitsPerSecond > 0) {
                lines.Add("RATE " + FormatBitsPerSecond(document.EstimatedBitsPerSecond));
            }

            if (isDownload) {
                lines.Add("SAVING TO USER DOWNLOADS");
            }

            if (document.IsPlainText && !string.IsNullOrWhiteSpace(document.Body)) {
                string[] bodyLines = document.Body.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < bodyLines.Length; i++) {
                    lines.Add(bodyLines[i]);
                }
            } else if (document.IsHtmlDocument) {
                lines.Add("RENDERING MARKUP...");
                if (!string.IsNullOrWhiteSpace(document.Title)) {
                    lines.Add(document.Title);
                }
            } else if (document.IsImage) {
                lines.Add("DECOMPRESSING IMAGE...");
            } else {
                lines.Add("FETCHING BINARY RESOURCE...");
            }

            if (lines.Count == 0) {
                lines.Add("LOADING...");
            }

            return lines;
        }

        private void RenderDocumentNow(WebBrowserDocument document) {
            StopPageAudio();

            currentDocument = document;
            pageHost.Clear();

            pageHost.style.height = StyleKeyword.Null;
            pageHost.style.minHeight = StyleKeyword.Null;

            titleLabel.text = string.IsNullOrWhiteSpace(document.Title)
                ? document.Address.HostName
                : document.Title;

            SetAddressValue(document.Address.ToString());

            if (document.IsHtmlDocument) {
                RenderHtmlDocument(document);
                SetStatus("OK · " + document.ResolvedIp);
                return;
            }

            if (document.IsPlainText) {
                RenderPlainTextDocument(document);
                SetStatus("TEXT · " + document.ResolvedIp);
                return;
            }

            if (document.IsImage) {
                RenderImageDocument(document);
                SetStatus("IMAGE · " + document.ResolvedIp);
                return;
            }

            RenderDownloadDocument(document);
            SetStatus("FILE · " + document.ResolvedIp);
        }

        private VisualElement BuildDocumentVisual(WebBrowserDocument document) {
            if (document.IsHtmlDocument) {
                if (document.DocumentAsset == null) {
                    return BuildErrorVisual("PAGE ERROR", "HTML document did not include a VisualTreeAsset.");
                }

                VisualElement pageRoot = document.DocumentAsset.CloneTree();
                pageRoot.style.display = DisplayStyle.Flex;
                pageRoot.style.width = Length.Percent(100);
                pageRoot.style.flexGrow = 0;
                pageRoot.style.flexShrink = 0;
                pageRoot.style.alignSelf = Align.Stretch;

                BindGenericPageLinks(pageRoot);
                BindDynamicPageElements(pageRoot, document);
                return pageRoot;
            }

            if (document.IsPlainText) {
                VisualElement shell = new VisualElement();
                shell.AddToClassList("browser-fallback-page");

                Label heading = new Label(document.Title);
                heading.AddToClassList("browser-fallback-title");
                shell.Add(heading);

                Label body = new Label(document.Body);
                body.AddToClassList("browser-plain-text");
                shell.Add(body);

                return shell;
            }

            if (document.IsImage) {
                VisualElement shell = new VisualElement();
                shell.AddToClassList("browser-fallback-page");

                Label heading = new Label(document.Title);
                heading.AddToClassList("browser-fallback-title");
                shell.Add(heading);

                Label body = new Label("Image file resolved from:\n" + document.SourceFilePath);
                body.AddToClassList("browser-fallback-body");
                shell.Add(body);

                return shell;
            }

            VisualElement downloadShell = new VisualElement();
            downloadShell.AddToClassList("browser-fallback-page");

            Label downloadHeading = new Label("download");
            downloadHeading.AddToClassList("browser-fallback-title");
            downloadShell.Add(downloadHeading);

            Label fileName = new Label(string.IsNullOrWhiteSpace(document.Title) ? "(unnamed file)" : document.Title);
            fileName.AddToClassList("browser-download-name");
            downloadShell.Add(fileName);

            Label path = new Label(document.SourceFilePath);
            path.AddToClassList("browser-fallback-body");
            downloadShell.Add(path);

            Label note = new Label("This resource resolved successfully as a non-page file.");
            note.AddToClassList("browser-fallback-body");
            downloadShell.Add(note);

            return downloadShell;
        }

        private VisualElement BuildErrorVisual(string title, string message) {
            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label(title);
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label(message);
            body.AddToClassList("browser-fallback-body");
            shell.Add(body);

            return shell;
        }

        private void RenderHtmlDocument(WebBrowserDocument document) {
            if (document.DocumentAsset == null) {
                StopPageAudio();
                RenderErrorPage("PAGE ERROR", "HTML document did not include a VisualTreeAsset.");
                SetStatus("PAGE ERROR.");
                return;
            }

            VisualElement pageRoot = document.DocumentAsset.CloneTree();
            pageRoot.style.flexGrow = 1;
            pageHost.Add(pageRoot);

            BindGenericPageLinks(pageRoot);
            BindDynamicPageElements(pageRoot, document);
        }

        private void BindGenericPageLinks(VisualElement pageRoot) {
            List<BrowserLinkButton> customButtons = pageRoot.Query<BrowserLinkButton>().ToList();
            for (int i = 0; i < customButtons.Count; i++) {
                BrowserLinkButton button = customButtons[i];
                if (button == null || string.IsNullOrWhiteSpace(button.href)) {
                    continue;
                }

                BindLinkTarget(button, button.href.Trim(), button.download);
            }

            List<BrowserHyperlink> hyperlinks = pageRoot.Query<BrowserHyperlink>().ToList();
            for (int i = 0; i < hyperlinks.Count; i++) {
                BrowserHyperlink hyperlink = hyperlinks[i];
                if (hyperlink == null || string.IsNullOrWhiteSpace(hyperlink.href)) {
                    continue;
                }

                BindLinkTarget(hyperlink, hyperlink.href.Trim(), hyperlink.download);
            }

            List<Button> legacyButtons = pageRoot.Query<Button>().ToList();
            for (int i = 0; i < legacyButtons.Count; i++) {
                Button button = legacyButtons[i];
                if (button == null || button is BrowserLinkButton || string.IsNullOrWhiteSpace(button.name)) {
                    continue;
                }

                if (button.name.StartsWith(LegacyLinkPrefix, StringComparison.OrdinalIgnoreCase)) {
                    string target = button.name.Substring(LegacyLinkPrefix.Length).Trim();
                    if (target.Length == 0) {
                        continue;
                    }

                    button.clicked += () => NavigateTo(target, true);
                    continue;
                }

                if (button.name.StartsWith(LegacyDownloadPrefix, StringComparison.OrdinalIgnoreCase)) {
                    string target = button.name.Substring(LegacyDownloadPrefix.Length).Trim();
                    if (target.Length == 0) {
                        continue;
                    }

                    button.clicked += () => DownloadTarget(target);
                }
            }
        }

        private void BindDynamicPageElements(VisualElement pageRoot, WebBrowserDocument document) {
            List<BrowserMarqueeLabel> marqueeLabels = pageRoot.Query<BrowserMarqueeLabel>().ToList();
            for (int i = 0; i < marqueeLabels.Count; i++) {
                BrowserMarqueeLabel marquee = marqueeLabels[i];
                marquee.SetSourceText(marquee.text);
            }

            List<BrowserBlinkLabel> blinkLabels = pageRoot.Query<BrowserBlinkLabel>().ToList();
            for (int i = 0; i < blinkLabels.Count; i++) {
                BrowserBlinkLabel blink = blinkLabels[i];
                blink.style.visibility = Visibility.Visible;
            }

            List<BrowserImage> images = pageRoot.Query<BrowserImage>().ToList();
            for (int i = 0; i < images.Count; i++) {
                BrowserImage image = images[i];
                if (image == null || string.IsNullOrWhiteSpace(image.src)) {
                    continue;
                }

                BindBrowserImage(image, document, image.src.Trim());
            }

            List<BrowserAutoSound> sounds = pageRoot.Query<BrowserAutoSound>().ToList();
            for (int i = 0; i < sounds.Count; i++) {
                BrowserAutoSound sound = sounds[i];
                if (sound == null || !sound.autoplay || string.IsNullOrWhiteSpace(sound.src)) {
                    continue;
                }

                PlayBrowserSound(document, sound.src.Trim(), sound.loop, sound.volume);
            }
        }

        private void BindBrowserImage(BrowserImage imageElement, WebBrowserDocument pageDocument, string src) {
            try {
                WebBrowserDocument resourceDocument = ResolveEmbeddedResourceDocument(pageDocument, src);
                if (resourceDocument == null) {
                    return;
                }

                Object fileAsset = ResolveResourceFileAsset(resourceDocument);
                Texture2D texture = ExtractTexture(fileAsset);

                if (texture == null) {
                    Debug.LogWarning(
                        "WebBrowserWindowController: Failed to extract a texture for browser image '" + src + "'."
                    );
                    return;
                }

                imageElement.style.backgroundImage = new StyleBackground(texture);
                imageElement.AddToClassList("browser-image-loaded");
            } catch (Exception exception) {
                Debug.LogWarning(
                    "WebBrowserWindowController: Failed to bind browser image '" + src + "'. " + exception.Message
                );
            }
        }

        private void PlayBrowserSound(WebBrowserDocument pageDocument, string src, bool loop, float volume) {
            try {
                WebBrowserDocument resourceDocument = ResolveEmbeddedResourceDocument(pageDocument, src);
                if (resourceDocument == null) {
                    return;
                }

                Object fileAsset = ResolveResourceFileAsset(resourceDocument);
                AudioClip clip = ExtractAudioClip(fileAsset);

                if (clip == null) {
                    Debug.LogWarning(
                        "WebBrowserWindowController: Failed to extract an audio clip for browser sound '" + src + "'."
                    );
                    return;
                }

                if (_program.RuntimeContext.HostComputer == null) {
                    return;
                }

                _program.RuntimeContext.HostComputer.PlayRuntimeAudio(
                    clip,
                    GetPageAudioOwnerId(),
                    loop,
                    Mathf.Clamp01(volume),
                    0f
                );
            } catch (Exception exception) {
                Debug.LogWarning(
                    "WebBrowserWindowController: Failed to play browser sound '" + src + "'. " + exception.Message
                );
            }
        }

        private WebBrowserDocument ResolveEmbeddedResourceDocument(WebBrowserDocument pageDocument, string target) {
            if (pageDocument == null) {
                throw new InvalidOperationException(
                    "Cannot resolve an embedded browser resource without a current page document."
                );
            }

            string absoluteAddress = ResolveEmbeddedTargetAddress(pageDocument, target);
            WebBrowserNavigationResult result = _program.WebBrowserClient.Navigate(absoluteAddress);

            if (!result.Success || result.Document == null) {
                throw new InvalidOperationException(
                    "Embedded browser resource could not be loaded from '" + absoluteAddress + "'."
                );
            }

            return result.Document;
        }

        private string ResolveEmbeddedTargetAddress(WebBrowserDocument pageDocument, string target) {
            string trimmed = string.IsNullOrWhiteSpace(target) ? string.Empty : target.Trim();

            if (trimmed.Length == 0) {
                throw new InvalidOperationException("Embedded browser resource target cannot be empty.");
            }

            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) {
                return trimmed;
            }

            if (trimmed.StartsWith("/")) {
                return BuildAbsoluteAddress(pageDocument.Address, trimmed);
            }

            string currentPath = pageDocument.Address.Path;
            string currentDirectory = currentPath.EndsWith("/", StringComparison.Ordinal)
                ? currentPath
                : ComputerPath.GetDirectoryName(currentPath);

            string combinedPath = ComputerPath.Combine(currentDirectory, trimmed);
            return BuildAbsoluteAddress(pageDocument.Address, combinedPath);
        }

        private Object ResolveResourceFileAsset(WebBrowserDocument document) {
            if (document == null) {
                return null;
            }

            if (_program == null || _program.RuntimeContext == null || _program.RuntimeContext.ComputerWorld == null) {
                return null;
            }

            if (string.IsNullOrWhiteSpace(document.SourceNodeId)) {
                return null;
            }

            NetworkNodeState node = _program.RuntimeContext.ComputerWorld.GetNodeById(document.SourceNodeId);
            if (node == null) {
                return null;
            }

            ComputerDeviceState localDeviceState;
            try {
                localDeviceState = node.GetComputerDeviceOrThrow();
            } catch {
                return null;
            }

            StorageDeviceState device = null;

            if (!string.IsNullOrWhiteSpace(document.SourceDeviceId)) {
                for (int i = 0; i < localDeviceState.StorageDevices.Count; i++) {
                    StorageDeviceState candidate = localDeviceState.StorageDevices[i];
                    if (candidate != null &&
                        string.Equals(candidate.Id, document.SourceDeviceId, StringComparison.OrdinalIgnoreCase)) {
                        device = candidate;
                        break;
                    }
                }
            }

            if (device == null && localDeviceState.StorageDevices.Count > 0) {
                device = localDeviceState.StorageDevices[0];
            }

            if (device == null || string.IsNullOrWhiteSpace(document.SourceFilePath)) {
                return null;
            }

            FileEntryState fileEntry = device.GetFile(document.SourceFilePath);
            if (fileEntry == null || fileEntry.File == null) {
                return null;
            }

            return fileEntry.File;
        }

        private static Texture2D ExtractTexture(Object fileAsset) {
            if (fileAsset == null) {
                return null;
            }

            if (fileAsset is ImageFile imageFile) {
                return imageFile.texture;
            }

            return null;
        }

        private static AudioClip ExtractAudioClip(Object fileAsset) {
            if (fileAsset == null) {
                return null;
            }

            if (fileAsset is SoundFile soundFile) {
                return soundFile.clip;
            }

            return null;
        }

        private static bool TryGetMemberValue<T>(object instance, string memberName, out T value) where T : class {
            value = null;

            if (instance == null || string.IsNullOrWhiteSpace(memberName)) {
                return false;
            }

            Type type = instance.GetType();

            FieldInfo field = type.GetField(
                memberName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase
            );
            if (field != null && typeof(T).IsAssignableFrom(field.FieldType)) {
                value = field.GetValue(instance) as T;
                return value != null;
            }

            PropertyInfo property = type.GetProperty(
                memberName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase
            );
            if (property != null && property.CanRead &&
                typeof(T).IsAssignableFrom(property.PropertyType)) {
                value = property.GetValue(instance) as T;
                return value != null;
            }

            return false;
        }

        private void StopPageAudio() {
            if (_program == null || _program.RuntimeContext == null || _program.RuntimeContext.HostComputer == null) {
                return;
            }

            _program.RuntimeContext.HostComputer.StopRuntimeAudio(GetPageAudioOwnerId());
        }

        private string GetPageAudioOwnerId() {
            int processId = _program != null && _program.RuntimeContext != null
                ? _program.RuntimeContext.SourceProcessId
                : -1;

            if (processId > 0) {
                return "process:" + processId + ":browser-page";
            }

            return "browser-page";
        }

        private void BindLinkTarget(VisualElement element, string target, bool isDownload) {
            if (element == null) {
                return;
            }

            element.RegisterCallback<ClickEvent>(_ => {
                if (isDownload) {
                    DownloadTarget(target);
                    return;
                }

                NavigateTo(target, true);
            });

            element.RegisterCallback<KeyDownEvent>(evt => {
                if (evt.keyCode != KeyCode.Return &&
                    evt.keyCode != KeyCode.KeypadEnter &&
                    evt.keyCode != KeyCode.Space) {
                    return;
                }

                evt.StopImmediatePropagation();
                evt.StopPropagation();
                element.focusController?.IgnoreEvent(evt);

                if (isDownload) {
                    DownloadTarget(target);
                    return;
                }

                NavigateTo(target, true);
            }, TrickleDown.TrickleDown);
        }

        private void RenderLoadingPage(string bodyText) {
            pageHost.Clear();

            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label(pendingOperation == PendingOperation.Download ? "download" : "loading");
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label(bodyText ?? string.Empty);
            body.AddToClassList("browser-plain-text");
            shell.Add(body);

            pageHost.Add(shell);
        }

        private void RenderBlankPage() {
            StopPageAudio();
            pageHost.Clear();

            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label("browser ready");
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label("Enter a URL address to visit a host on the world wide web.");
            body.AddToClassList("browser-fallback-body");
            shell.Add(body);

            pageHost.Add(shell);
        }

        private void RenderErrorPage(string title, string message) {
            currentDocument = null;
            StopPageAudio();
            pageHost.Clear();

            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label(title);
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label(message);
            body.AddToClassList("browser-fallback-body");
            shell.Add(body);

            pageHost.Add(shell);
            titleLabel.text = "Browser";
        }

        private void RenderPlainTextDocument(WebBrowserDocument document) {
            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label(document.Title);
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label(document.Body);
            body.AddToClassList("browser-plain-text");
            shell.Add(body);

            pageHost.Add(shell);
        }

        private void RenderImageDocument(WebBrowserDocument document) {
            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label(document.Title);
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label body = new Label("Image file resolved from:\n" + document.SourceFilePath);
            body.AddToClassList("browser-fallback-body");
            shell.Add(body);

            Object fileAsset = ResolveResourceFileAsset(document);
            Texture2D texture = ExtractTexture(fileAsset);

            if (texture != null) {
                VisualElement image = new VisualElement();
                image.AddToClassList("browser-image-preview");
                image.style.backgroundImage = new StyleBackground(texture);
                shell.Add(image);
            }

            pageHost.Add(shell);
        }

        private void RenderDownloadDocument(WebBrowserDocument document) {
            VisualElement shell = new VisualElement();
            shell.AddToClassList("browser-fallback-page");

            Label heading = new Label("download");
            heading.AddToClassList("browser-fallback-title");
            shell.Add(heading);

            Label fileName = new Label(string.IsNullOrWhiteSpace(document.Title) ? "(unnamed file)" : document.Title);
            fileName.AddToClassList("browser-download-name");
            shell.Add(fileName);

            Label path = new Label(document.SourceFilePath);
            path.AddToClassList("browser-fallback-body");
            shell.Add(path);

            Label note = new Label("This resource resolved successfully as a non-page file.");
            note.AddToClassList("browser-fallback-body");
            shell.Add(note);

            pageHost.Add(shell);
        }

        private void UpdateNavigationButtons() {
            backButton.SetEnabled(historyIndex > 0);
        }

        private void SetAddressValue(string value) {
            currentAddressText = value ?? string.Empty;

            suppressAddressValueChanged = true;
            addressField.value = currentAddressText;
            suppressAddressValueChanged = false;
        }

        private void SetStatus(string text) {
            statusLabel.text = text ?? string.Empty;
        }

        private static string BuildAbsoluteAddress(WebBrowserAddress currentAddress, string path) {
            string scheme = currentAddress.Secure ? "https" : "http";
            bool defaultPort = (!currentAddress.Secure && currentAddress.Port == 80) ||
                               (currentAddress.Secure && currentAddress.Port == 443);

            if (defaultPort) {
                return scheme + "://" + currentAddress.HostName + path;
            }

            return scheme + "://" + currentAddress.HostName + ":" + currentAddress.Port + path;
        }

        private static string FormatBytes(int byteCount) {
            float value = Mathf.Max(0, byteCount);

            if (value >= 1024f * 1024f) {
                return (value / (1024f * 1024f)).ToString("0.0") + " MB";
            }

            if (value >= 1024f) {
                return (value / 1024f).ToString("0.0") + " KB";
            }

            return ((int)value) + " B";
        }

        private static string FormatBitsPerSecond(int bitsPerSecond) {
            float value = Mathf.Max(0, bitsPerSecond);

            if (value >= 1_000_000f) {
                return (value / 1_000_000f).ToString("0.0") + " Mbps";
            }

            if (value >= 1_000f) {
                return (value / 1_000f).ToString("0.0") + " Kbps";
            }

            return ((int)value) + " bps";
        }

        private enum PendingOperation {
            None,
            Navigate,
            Download
        }
    }
}
