using System;
using RiseOn.Utils.Pause;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Platforms.Editor {
    internal sealed class ConsentEditorDialogHost : MonoBehaviour {
        private PanelSettings panel;
        private VisualElement overlay;
        private bool? dark;
        private VisualElement previousFocus;
        private IDisposable gameplayPause;
        private IDisposable audioPause;

        internal VisualElement Card { get; private set; }
        internal bool Closing { get; private set; }

        internal void Pause() {
            gameplayPause = IGameplayPauseHandler.EditorPause();
            audioPause = IAudioPauseHandler.EditorPause();
        }

        internal void ReleasePause() {
            var gameplay = gameplayPause;
            var audio = audioPause;
            gameplayPause = null;
            audioPause = null;
            try { audio?.Dispose(); }
            finally { gameplay?.Dispose(); }
        }

        internal void Build(string title, string message, string look, int sortingOrder) {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.sortingOrder = sortingOrder;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(360, 640);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0;
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ConsentTheme");
            if (!panel.themeStyleSheet) throw new InvalidOperationException("Consent's runtime theme is missing.");
            var document = GetComponent<UIDocument>();
            document.panelSettings = panel;
            overlay = document.rootVisualElement;
            overlay.name = "consent-modal";
            overlay.AddToClassList("overlay");
            overlay.RegisterCallback<NavigationCancelEvent>(e => e.StopPropagation());
            overlay.RegisterCallback<NavigationMoveEvent>(e => {
                if (e.direction is NavigationMoveEvent.Direction.None) return;
                MoveFocus(this, e.direction is NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Previous);
                overlay.focusController.IgnoreEvent(e);
                e.StopPropagation();
            });
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("scroll");
            scroll.contentContainer.AddToClassList("scroll-content");
            overlay.Add(scroll);
            Card = new VisualElement { name = "consent-card" };
            Card.AddToClassList("card");
            Card.AddToClassList(look);
            scroll.Add(Card);
            var heading = new Label(title);
            heading.AddToClassList("title");
            Card.Add(heading);
            var body = new Label(message);
            body.AddToClassList("message");
            Card.Add(body);
            ApplyTheme();
            overlay.schedule.Execute(ApplyTheme).Every(250);
            overlay.style.opacity = 0;
            overlay.schedule.Execute(() => overlay.style.opacity = 1).ExecuteLater(16);

            static void MoveFocus(ConsentEditorDialogHost context, bool backward) {
                var controls = context.Card.Query<VisualElement>().Where(element => element is Button or Toggle).ToList();
                var focused = context.overlay.focusController.focusedElement as VisualElement;
                var current = controls.FindIndex(control => control == focused || control.Contains(focused));
                if (controls.Count > 0) controls[current < 0 ? (backward ? controls.Count - 1 : 0) : (current + (backward ? controls.Count - 1 : 1)) % controls.Count].Focus();
            }
        }

        internal void FocusFirst() {
            overlay.schedule.Execute(() => {
                previousFocus = overlay.focusController.focusedElement as VisualElement;
                Card.Q<Button>()?.Focus();
            }).ExecuteLater(20);
        }

        internal void Close(Action picked) {
            Closing = true;
            overlay.style.opacity = 0;
            Card.SetEnabled(false);
            overlay.schedule.Execute(() => {
                Destroy(gameObject);
                picked?.Invoke();
            }).ExecuteLater(150);
        }

        private void ApplyTheme() {
            var current = ConsentTheme.IsDark;
            if (dark == current) return;
            dark = current;
            RiseOn.Utils.UIToolkitTheme.Apply(overlay, current);
            overlay.EnableInClassList("riseon-dark", current);
            overlay.EnableInClassList("riseon-light", !current);
        }

        private void OnDestroy() {
            try {
                previousFocus?.Focus();
            } finally {
                try { if (panel) Destroy(panel); }
                finally { ReleasePause(); }
            }
        }
    }
}