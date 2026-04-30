#if UNITY_2021_1_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PixelCrushers.DialogueSystem.UIToolkit {
    /// <summary>
    ///     Custom Dialogue System UI Toolkit dialogue UI for Netpunk.
    ///     Keeps Dialogue Manager integration intact while adding:
    ///     - transcript history
    ///     - dynamic response list
    ///     - player choices committed into history
    /// </summary>
    public class DialogueMenuController : AbstractDialogueUI, IDialogueUI {
        [SerializeField] private UIToolkitRootElements rootElements;
        [SerializeField] private UIToolkitAlertElements alertElements;
        [SerializeField] private UIToolkitDialogueElements dialogueElements;
        [SerializeField] private UIToolkitQTEElements qteElements;

        private readonly List<Button> _dynamicResponseButtons = new();
        private VisualElement _conversationHistory;

        private ScrollView _conversationScrollView;

        private UIDocument _document;
        private VisualElement _dynamicResponseContainer;

        private VisualElement _npcPortraitImage;
        private Label _npcPortraitLabel;
        private Label _npcSubtitleLabel;

        private VisualElement _pcPortraitImage;
        private Label _pcPortraitLabel;
        private Label _pcSubtitleLabel;

        public override AbstractUIRoot uiRootControls => rootElements;
        public override AbstractDialogueUIControls dialogueControls => dialogueElements;
        public override AbstractUIQTEControls qteControls => qteElements;
        public override AbstractUIAlertControls alertControls => alertElements;

        public override void Awake() {
            base.Awake();

            _document = GetComponent<UIDocument>();
            CacheVisualElements();

            // Use our own response click handler wrapper.
            dialogueElements.Initialize(OnContinueConversation, OnResponseButtonClickedInternal);
        }

        public override void Update() {
            base.Update();

            var responseMenu = dialogueElements.responseMenuControls as UIToolkitResponseMenuElements;
            if (responseMenu != null) {
                responseMenu.DoUpdate();
            }
        }

        public override void Open() {
            base.Open();
            OpenSubtitlePanelsOnStart();
            ClearDynamicResponses();
        }

        public override void ShowSubtitle(Subtitle subtitle) {
            var panel = GetSubtitlePanel(subtitle);
            if (panel != null) {
                HideOtherApplicablePanels(panel);
                panel.ShowSubtitle(subtitle);
                ScrollToBottomLater();
            }
        }

        public override void HideSubtitle(Subtitle subtitle) {
            var panel = GetSubtitlePanel(subtitle);
            if (panel == null) {
                return;
            }

            // Before hiding the live panel, commit its contents into history.
            CommitCurrentSubtitlePanelToHistory(subtitle);

            if (!panel.ShouldStayVisible) {
                panel.Hide();
            }

            ScrollToBottomLater();
        }

        public override void ShowResponses(Subtitle subtitle, Response[] responses, float timeout) {
            // Keep Dialogue System state handling.
            base.ShowResponses(subtitle, responses, timeout);

            BuildDynamicResponses(responses);
            ScrollToBottomLater();
        }

        protected virtual void CacheVisualElements() {
            if (_document == null || _document.rootVisualElement == null) {
                return;
            }

            var root = _document.rootVisualElement;

            _conversationScrollView = root.Q<ScrollView>("ConversationScrollView");
            _conversationHistory = root.Q<VisualElement>("ConversationHistory");
            _dynamicResponseContainer = root.Q<VisualElement>("DynamicResponseContainer");

            _npcPortraitImage = root.Q<VisualElement>("NPCPortraitImage");
            _npcPortraitLabel = root.Q<Label>("NPCPortraitLabel");
            _npcSubtitleLabel = root.Q<Label>("NPCSubtitleLabel");

            _pcPortraitImage = root.Q<VisualElement>("PCPortraitImage");
            _pcPortraitLabel = root.Q<Label>("PCPortraitLabel");
            _pcSubtitleLabel = root.Q<Label>("PCSubtitleLabel");
        }

        protected virtual void BuildDynamicResponses(Response[] responses) {
            ClearDynamicResponses();

            if (_dynamicResponseContainer == null || responses == null || responses.Length == 0) {
                return;
            }

            for (var i = 0; i < responses.Length; i++) {
                var responseIndex = i;
                var responseText = GetResponseText(responses[i]);

                var button = new Button(() => {
                    CommitPlayerResponseToHistory(responseText);
                    ClearDynamicResponses();
                    OnClick(responseIndex);
                    ScrollToBottomLater();
                });

                button.name = $"DynamicResponseButton{responseIndex}";
                button.text = $"> {responseText}";
                button.AddToClassList("response-button-inline");

                _dynamicResponseContainer.Add(button);
                _dynamicResponseButtons.Add(button);
            }
        }

        protected virtual void ClearDynamicResponses() {
            if (_dynamicResponseContainer != null) {
                _dynamicResponseContainer.Clear();
            }

            _dynamicResponseButtons.Clear();
        }

        protected virtual string GetResponseText(Response response) {
            if (response == null) {
                return string.Empty;
            }

            // This is the most likely field you want in Dialogue System.
            // If your local version differs, change this one line.
            return response.formattedText.text;
        }

        protected virtual void CommitPlayerResponseToHistory(string responseText) {
            if (_conversationHistory == null || string.IsNullOrEmpty(responseText)) {
                return;
            }

            var row = CreateHistoryRow(
                "You",
                responseText,
                null,
                true,
                true);

            _conversationHistory.Add(row);
        }

        protected virtual void CommitCurrentSubtitlePanelToHistory(Subtitle subtitle) {
            if (_conversationHistory == null || subtitle == null) {
                return;
            }

            var isNPC = subtitle.speakerInfo != null && subtitle.speakerInfo.isNPC;

            var speakerLabel = isNPC ? _npcPortraitLabel : _pcPortraitLabel;
            var subtitleLabel = isNPC ? _npcSubtitleLabel : _pcSubtitleLabel;
            var portraitImage = isNPC ? _npcPortraitImage : _pcPortraitImage;

            var speakerName = speakerLabel != null ? speakerLabel.text : string.Empty;
            var bodyText = subtitleLabel != null ? subtitleLabel.text : string.Empty;

            if (string.IsNullOrEmpty(bodyText)) {
                return;
            }

            StyleBackground portraitSource = default;
            if (portraitImage != null) {
                portraitSource = portraitImage.resolvedStyle.backgroundImage;
            }

            var row = CreateHistoryRow(
                speakerName,
                bodyText,
                portraitSource,
                !isNPC,
                false);

            _conversationHistory.Add(row);
        }

        protected virtual VisualElement CreateHistoryRow(
            string speakerName,
            string bodyText,
            StyleBackground portraitSource,
            bool isPlayer,
            bool isChoice) {
            var row = new VisualElement();
            row.AddToClassList("history-row");

            if (isPlayer) {
                row.AddToClassList("pc");
            } else {
                row.AddToClassList("npc");
            }

            if (isChoice) {
                row.AddToClassList("choice");
            }

            var portrait = new VisualElement();
            portrait.AddToClassList("history-portrait");

            if (!isChoice && portraitSource.value.texture != null) {
                portrait.style.backgroundImage = portraitSource;
            } else {
                portrait.AddToClassList("hidden");
            }

            var textContainer = new VisualElement();
            textContainer.AddToClassList("history-text-container");

            var label = new Label();
            label.AddToClassList("history-line");

            if (!string.IsNullOrEmpty(speakerName)) {
                label.text = $"{speakerName}: {bodyText}";
            } else {
                label.text = bodyText;
            }

            if (isPlayer) {
                label.AddToClassList("pc-text");
            }

            if (isChoice) {
                label.AddToClassList("choice-text");
            }

            textContainer.Add(label);

            row.Add(portrait);
            row.Add(textContainer);

            return row;
        }

        protected virtual void ScrollToBottomLater() {
            if (_conversationScrollView == null) {
                return;
            }

            _conversationScrollView.schedule.Execute(() => {
                if (_conversationScrollView == null) {
                    return;
                }

                _conversationScrollView.scrollOffset = new Vector2(
                    _conversationScrollView.scrollOffset.x,
                    999999f);
            });
        }

        private void OnResponseButtonClickedInternal(object data) {
            if (data is int responseIndex) {
                OnClick(responseIndex);
            }
        }

        protected virtual UIToolkitSubtitleElements GetSubtitlePanel(int index) {
            return 0 <= index && index < dialogueElements.SubtitlePanelElements.Count
                ? dialogueElements.SubtitlePanelElements[index]
                : null;
        }

        protected virtual UIToolkitSubtitleElements GetSubtitlePanel(Subtitle subtitle) {
            if (subtitle == null) {
                return null;
            }

            var panel = GetSubtitlePanel(subtitle.formattedText.subtitlePanelNumber);
            if (panel != null) {
                return panel;
            }

            var dialogueActor = DialogueActor.GetDialogueActorComponent(subtitle.speakerInfo.transform);
            panel = GetDialogueActorSubtitlePanel(dialogueActor);
            if (panel != null) {
                return panel;
            }

            return subtitle.speakerInfo.isNPC
                ? dialogueElements.npcSubtitleControls as UIToolkitSubtitleElements
                : dialogueElements.pcSubtitleControls as UIToolkitSubtitleElements;
        }

        protected virtual UIToolkitSubtitleElements GetDialogueActorSubtitlePanel(DialogueActor dialogueActor) {
            if (dialogueActor != null &&
                dialogueActor.standardDialogueUISettings.subtitlePanelNumber != SubtitlePanelNumber.Default) {
                var index = PanelNumberUtility.GetSubtitlePanelIndex(
                    dialogueActor.standardDialogueUISettings.subtitlePanelNumber);

                return GetSubtitlePanel(index);
            }

            return null;
        }

        protected virtual void OpenSubtitlePanelsOnStart() {
            var conversation = DialogueManager.masterDatabase.GetConversation(DialogueManager.lastConversationStarted);
            if (conversation == null) {
                return;
            }

            var checkedPanels = new HashSet<UIToolkitSubtitleElements>();
            var checkedActorIDs = new HashSet<int>();

            var mainActorID = conversation.ActorID;
            var mainActor =
                DialogueManager.masterDatabase.GetActor(DialogueActor.GetActorName(DialogueManager.currentActor));
            if (mainActor != null) {
                mainActorID = mainActor.id;
            }

            CheckActorIDOnStartConversation(mainActorID, checkedActorIDs, checkedPanels);
            CheckActorIDOnStartConversation(conversation.ConversantID, checkedActorIDs, checkedPanels);

            for (var i = 0; i < conversation.dialogueEntries.Count; i++) {
                var actorID = conversation.dialogueEntries[i].ActorID;
                CheckActorIDOnStartConversation(actorID, checkedActorIDs, checkedPanels);
            }
        }

        protected virtual void CheckActorIDOnStartConversation(
            int actorID,
            HashSet<int> checkedActorIDs,
            HashSet<UIToolkitSubtitleElements> checkedPanels) {
            if (checkedActorIDs.Contains(actorID)) {
                return;
            }

            checkedActorIDs.Add(actorID);

            var actor = DialogueManager.MasterDatabase.GetActor(actorID);
            if (actor == null) {
                return;
            }

            var actorTransform = GetActorTransform(actor.Name);

            DialogueActor dialogueActor;
            var defaultPanel = actor.IsPlayer
                ? dialogueElements.PCSubtitleElements
                : dialogueElements.NPCSubtitleElements;

            var panel = GetActorTransformPanel(actorTransform, defaultPanel, out dialogueActor);

            if (panel == null && actorTransform == null && Debug.isDebugBuild) {
                Debug.LogWarning("Dialogue System: Can't determine what subtitle panel to use for " + actor.Name,
                    actorTransform);
            }

            if (panel == null || checkedPanels.Contains(panel)) {
                return;
            }

            checkedPanels.Add(panel);

            if (panel.Visibility == UIVisibility.AlwaysFromStart) {
                var actorPortrait = dialogueActor != null && dialogueActor.GetPortraitSprite() != null
                    ? dialogueActor.GetPortraitSprite()
                    : actor.GetPortraitSprite();

                var actorName = CharacterInfo.GetLocalizedDisplayNameInDatabase(actor.Name);
                panel.OpenOnStartConversation(actorPortrait, actorName, dialogueActor);
            }
        }

        protected virtual Transform GetActorTransform(string actorName) {
            var actorTransform = CharacterInfo.GetRegisteredActorTransform(actorName);
            if (actorTransform == null) {
                var go = GameObject.Find(actorName);
                if (go != null) {
                    actorTransform = go.transform;
                }
            }

            return actorTransform;
        }

        public virtual UIToolkitSubtitleElements GetActorTransformPanel(
            Transform speakerTransform,
            UIToolkitSubtitleElements defaultPanel,
            out DialogueActor dialogueActor) {
            dialogueActor = null;
            if (speakerTransform == null) {
                return defaultPanel;
            }

            dialogueActor = DialogueActor.GetDialogueActorComponent(speakerTransform);
            if (dialogueActor != null &&
                dialogueActor.standardDialogueUISettings.subtitlePanelNumber != SubtitlePanelNumber.Default) {
                var panel = GetDialogueActorSubtitlePanel(dialogueActor);
                if (panel != null) {
                    return panel;
                }
            }

            return defaultPanel;
        }

        protected virtual void HideOtherApplicablePanels(UIToolkitSubtitleElements panel) {
            foreach (var otherPanel in dialogueElements.SubtitlePanelElements) {
                if (otherPanel.IsSamePanel(panel)) {
                    continue;
                }

                if (otherPanel.ShouldStayVisible) {
                    continue;
                }

                otherPanel.Hide();
            }
        }

        public static void SetDisplay(VisualElement visualElement, bool value, bool setFocus = false) {
            if (visualElement == null) {
                return;
            }

            visualElement.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            if (setFocus) {
                visualElement.Focus();
            }
        }

        public static bool IsVisible(VisualElement visualElement) {
            if (visualElement == null) {
                return false;
            }

            return visualElement.style.display != DisplayStyle.None;
        }

        public static T GetVisualElement<T>(UIDocument document, string visualElementName) where T : VisualElement {
            if (document == null || document.rootVisualElement == null) {
                return null;
            }

            return document.rootVisualElement.Q<T>(visualElementName);
        }

        public static void SetInteractable(VisualElement rootVisualElement, bool value) {
            if (rootVisualElement == null) {
                return;
            }

            rootVisualElement.pickingMode = value ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
#endif