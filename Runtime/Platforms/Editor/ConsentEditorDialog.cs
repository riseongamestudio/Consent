using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace RiseOn.Consent.Platforms.Editor {
    internal readonly struct DialogChoice {
        public readonly string Text;
        public readonly Action Picked;

        public DialogChoice(string text, Action picked) {
            Text = text;
            Picked = picked;
        }
    }

    /// <summary>Editor-only stand-ins for the forms of UMP, which look the same on both systems.</summary>
    internal static class ConsentEditorDialog {
        internal static void Gdpr(Action consent, Action doNotConsent) {
            var host = Create($"{Application.productName} asks for your consent to use your personal data to:", "");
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
            var learnMore = new Button(() => {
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
            }) { text = "Learn more" };
            learnMore.AddToClassList("consent-choice");
            host.Card.Add(learnMore);
            details.RegisterCallback<GeometryChangedEvent>(_ => {
                if (expanded && animation == null) details.style.height = details.MeasureTextSize(details.text, details.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
            });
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

            static void AddText(ConsentFormStandIn host, string text) {
                var label = new Label(text);
                label.AddToClassList("message");
                host.Card.Add(label);
            }
        }

        internal static void UsStates(bool optedOut, Action<bool> confirmed) {
            var host = Create("Your privacy choices", "We and our partners may share your personal information to show you personalized ads. The privacy laws of some US states let you opt out of this sale or sharing.");
            var toggle = new Toggle("Do not sell or share my personal information") { value = optedOut, name = "opt-out" };
            host.Card.Add(toggle);
            AddChoice(host, new DialogChoice("Confirm", () => confirmed(toggle.value)));
            host.FocusFirst();
        }

        private static ConsentFormStandIn Create(string title, string message) {
            var host = new ConsentFormStandIn();
            host.Build(title, message);
            return host;
        }

        private static void AddChoice(ConsentFormStandIn host, DialogChoice choice) {
            var button = new Button(() => {
                if (host.Closing) return;
                host.Close(choice.Picked);
            }) { text = choice.Text };
            button.AddToClassList("consent-choice");
            host.Card.Add(button);
        }
    }
}