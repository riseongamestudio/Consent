using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace RiseOn.Consent.Platforms.Editor {
    internal enum DialogLook { IOSAlert, AndroidAlert }

    internal readonly struct DialogChoice {
        public readonly string Text;
        public readonly Action Picked;
        public readonly bool Stays;
        public readonly bool Preferred;

        public DialogChoice(string text, Action picked, bool stays = false, bool preferred = false) {
            Text = text;
            Picked = picked;
            Stays = stays;
            Preferred = preferred;
        }
    }

    /// <summary>Editor-only stand-ins; only the build's pack-owned notice has a prefab override.</summary>
    internal static class ConsentEditorDialog {
        internal static void Show(DialogLook look, string title, string message, params DialogChoice[] choices) {
            Show(look, title, message, false, choices);
        }

        internal static void Show(DialogLook look, string title, string message, bool pause, params DialogChoice[] choices) {
            var host = Create(title, message, look is DialogLook.IOSAlert ? "ios" : "android", pause);
            try {
                foreach (var choice in choices) AddChoice(host, choice);
                host.FocusFirst();
            } catch {
                try { host.ReleasePause(); }
                finally { UnityEngine.Object.Destroy(host.gameObject); }
                throw;
            }
        }

        internal static void Gdpr(Action consent, Action doNotConsent) {
            var host = Create($"Welcome to {Application.productName}", $"{Application.productName} asks for your consent to use your personal data to:", "ump");
            AddText(host, "Personalized advertising and content, advertising and content measurement, audience research and services development");
            AddText(host, "Store and/or access information on a device");
            var details = new Label("Your personal data will be processed, and information from your device (cookies, unique identifiers and other device data) may be stored, accessed and shared with third-party vendors, or used by this app alone.");
            details.name = "consent-details";
            details.AddToClassList("message");
            details.AddToClassList("details");
            details.style.display = DisplayStyle.None;
            var expanded = false;
            var progress = 0f;
            ValueAnimation<float> animation = null;
            host.Card.Add(new Button(() => {
                if (host.Closing) return;
                expanded = !expanded;
                if (animation != null) {
                    animation.onAnimationCompleted = null;
                    animation.Stop();
                }
                details.style.display = DisplayStyle.Flex;
                animation = details.experimental.animation.Start(progress, expanded ? 1f : 0f, 150, (element, value) => {
                    progress = value;
                    var height = details.MeasureTextSize(details.text, host.Card.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
                    element.style.height = height * value;
                    element.style.marginBottom = 16 * value;
                    element.style.opacity = value;
                }).OnCompleted(() => {
                    animation = null;
                    if (expanded) details.style.height = StyleKeyword.Auto;
                    else details.style.display = DisplayStyle.None;
                });
            }) { text = "Learn more" });
            details.RegisterCallback<DetachFromPanelEvent>(_ => {
                if (animation == null) return;
                animation.onAnimationCompleted = null;
                animation.Stop();
                animation = null;
            });
            host.Card.Add(details);
            AddChoice(host, new DialogChoice("Consent", consent));
            AddChoice(host, new DialogChoice("Do not consent", doNotConsent));
            host.FocusFirst();

            static void AddText(ConsentEditorDialogHost host, string text) {
                var label = new Label(text);
                label.AddToClassList("message");
                host.Card.Add(label);
            }
        }

        internal static void UsStates(bool optedOut, Action<bool> confirmed) {
            var host = Create("Your privacy choices", "We and our partners may share your personal information to show you personalized ads. The privacy laws of some US states let you opt out of this sale or sharing.", "ump");
            var toggle = new Toggle("Do not sell or share my personal information") { value = optedOut, name = "opt-out" };
            host.Card.Add(toggle);
            AddChoice(host, new DialogChoice("Confirm", () => confirmed(toggle.value)));
            host.FocusFirst();
        }

        private static ConsentEditorDialogHost Create(string title, string message, string look, bool pause = false) {
            var root = new GameObject("Consent Dialog", typeof(UIDocument), typeof(ConsentEditorDialogHost));
            UnityEngine.Object.DontDestroyOnLoad(root);
            var host = root.GetComponent<ConsentEditorDialogHost>();
            try {
                if (pause) host.Pause();
                host.Build(title, message, look, ConsentSettings.Load().sortingOrder);
                return host;
            } catch {
                try { host.ReleasePause(); }
                finally { UnityEngine.Object.Destroy(root); }
                throw;
            }
        }

        private static void AddChoice(ConsentEditorDialogHost host, DialogChoice choice) {
            var button = new Button(() => {
                if (host.Closing) return;
                if (choice.Stays) choice.Picked?.Invoke();
                else host.Close(choice.Picked);
            }) { text = choice.Text };
            if (choice.Preferred) button.AddToClassList("preferred");
            host.Card.Add(button);
        }
    }
}