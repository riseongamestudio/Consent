using System.Collections;
using System.Linq;
using NUnit.Framework;
using RiseOn.Consent.Platforms.Editor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiseOn.Consent.Tests {
    [PrebuildSetup("RiseOn.Bootstrap.Testing.BootTestSetup")]
    internal sealed class ConsentLayoutTests {
        [UnityTearDown]
        public IEnumerator Cleanup() {
            foreach (var document in Object.FindObjectsByType<UIDocument>().Where(document => document.name == "RiseOn Platform Stand-ins")) Object.Destroy(document.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PrivacyCheckboxFitsNarrowViewportsInBothThemesAndStates() {
            ConsentEditorDialog.UsStates(false, _ => { });
            var host = ConsentTestView.Document().rootVisualElement.Q("consent-card");
            var document = ConsentTestView.Document();
            var panel = document.panelSettings;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            var toggle = host.Q<Toggle>();
            foreach (var width in new[] { 300, 360 }) {
                var target = new RenderTexture(width, 800, 24);
                try {
                    panel.targetTexture = target;
                    foreach (var dark in new[] { false, true }) {
                        document.rootVisualElement.EnableInClassList("riseon-dark", dark);
                        document.rootVisualElement.EnableInClassList("riseon-light", !dark);
                        foreach (var selected in new[] { false, true }) {
                            if (toggle.value != selected) {
                                toggle.Focus();
                                using var submit = NavigationSubmitEvent.GetPooled();
                                toggle.SendEvent(submit);
                            }
                            yield return new WaitForSecondsRealtime(0.05f);
                            Assert.That(toggle.value, Is.EqualTo(selected));
                            var row = toggle.worldBound;
                            var label = toggle.Q<Label>(className: "unity-toggle__label").worldBound;
                            var input = toggle.Q(className: "unity-toggle__input").worldBound;
                            var checkmark = toggle.Q(className: "unity-toggle__checkmark").worldBound;
                            var context = $"width={width}, dark={dark}, checked={selected}: row={row}, label={label}, input={input}, checkmark={checkmark}";
                            Debug.Log(context);
                            Assert.That(checkmark.width, Is.GreaterThan(10), context);
                            Assert.That(input.width, Is.GreaterThanOrEqualTo(checkmark.width), context);
                            Assert.That(checkmark.xMin, Is.GreaterThanOrEqualTo(input.xMin - 0.5f), context);
                            Assert.That(checkmark.xMax, Is.LessThanOrEqualTo(input.xMax + 0.5f), context);
                            Assert.That(checkmark.xMax, Is.LessThanOrEqualTo(row.xMax + 0.5f), context);
                            Assert.That(checkmark.yMin, Is.GreaterThanOrEqualTo(row.yMin - 0.5f), context);
                            Assert.That(checkmark.yMax, Is.LessThanOrEqualTo(row.yMax + 0.5f), context);
                            Assert.That(label.xMax, Is.LessThanOrEqualTo(input.xMin + 0.5f), context);
                            Assert.That(label.height, Is.GreaterThanOrEqualTo(toggle.Q<Label>(className: "unity-toggle__label").MeasureTextSize(toggle.label, label.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y - 0.5f), context);
                            Assert.That(host.worldBound.xMin, Is.GreaterThanOrEqualTo(15), context);
                            Assert.That(host.worldBound.xMax, Is.LessThanOrEqualTo(width - 15), context);
                        }
                    }
                } finally {
                    panel.targetTexture = null;
                    Object.Destroy(target);
                }
            }
        }

        [UnityTest]
        public IEnumerator NestedControlsFollowThemeWithOverflowAndCheckboxStates() {
            ConsentEditorDialog.UsStates(false, _ => { });
            var host = ConsentTestView.Document().rootVisualElement.Q("consent-card");
            var document = ConsentTestView.Document();
            var root = document.rootVisualElement.Q("consent-form");
            var panel = document.panelSettings;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            var target = new RenderTexture(360, 260, 24);
            try {
                panel.targetTexture = target;
                var scroll = root.Q<ScrollView>();
                var toggle = host.Q<Toggle>();
                // Controls added after the initial theme call inherit it too.
                var input = new TextField("Fixture input");
                var popup = new DropdownField("Fixture choice", new System.Collections.Generic.List<string> { "One", "Two" }, 0);
                var foldout = new Foldout { text = "Fixture foldout", value = true };
                host.Add(input);
                host.Add(popup);
                host.Add(foldout);
                foreach (var dark in new[] { false, true }) {
                    RiseOn.Core.UIToolkitTheme.Apply(root, dark);
                    root.EnableInClassList("riseon-dark", dark);
                    root.EnableInClassList("riseon-light", !dark);
                    foreach (var selected in new[] { false, true }) {
                        toggle.value = selected;
                        foreach (var enabled in new[] { true, false }) {
                            host.SetEnabled(enabled);
                            yield return new WaitForSecondsRealtime(0.1f);
                            var context = $"dark={dark}, selected={selected}, enabled={enabled}";
                            Assert.That(scroll.verticalScroller.highValue, Is.GreaterThan(0), context);
                            Assert.That(scroll.horizontalScrollerVisibility, Is.EqualTo(ScrollerVisibility.Hidden), context);
                            Assert.That(scroll.verticalScrollerVisibility, Is.EqualTo(ScrollerVisibility.Hidden), context);
                            var control = dark ? new Color32(51, 64, 83, 255) : new Color32(235, 241, 252, 255);
                            AssertColor(toggle.Q(className: "unity-toggle__checkmark"), control, context);
                            AssertColor(host.Q<Button>(), dark ? control : new Color32(26, 98, 218, 255), context);
                            AssertColor(input.Q(className: "unity-base-text-field__input"), control, context);
                            AssertColor(popup.Q(className: "unity-base-popup-field__input"), control, context);
                            var text = dark ? new Color32(238, 238, 240, 255) : new Color32(25, 25, 25, 255);
                            Assert.That((Color32)toggle.Q<Label>().resolvedStyle.color, Is.EqualTo(text), context);
                            var output = System.Environment.GetEnvironmentVariable("G_SWEEP_SHOTS");
                            if (!string.IsNullOrEmpty(output)) {
                                System.IO.Directory.CreateDirectory(output);
                                var previous = RenderTexture.active;
                                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                                try {
                                    RenderTexture.active = target;
                                    texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                                    texture.Apply();
                                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"consent-{dark}-{selected}-{enabled}.png"), texture.EncodeToPNG());
                                } finally {
                                    RenderTexture.active = previous;
                                    Object.Destroy(texture);
                                }
                            }
                        }
                    }
                }
            } finally {
                panel.targetTexture = null;
                Object.Destroy(target);
            }

            static void AssertColor(VisualElement element, Color32 expected, string context) {
                Assert.That(element, Is.Not.Null, context);
                Assert.That((Color32)element.resolvedStyle.backgroundColor, Is.EqualTo(expected), element.name + " " + context);
            }
        }

        [UnityTest]
        public IEnumerator PointerOpenedDropdownUsesViewThemeWithoutPriorFieldFocus() {
            ConsentEditorDialog.UsStates(false, _ => { });
            var host = ConsentTestView.Document().rootVisualElement.Q("consent-card");
            var document = ConsentTestView.Document();
            var root = document.rootVisualElement.Q("consent-form");
            var panel = document.panelSettings;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            var target = new RenderTexture(360, 380, 24);
            try {
                panel.targetTexture = target;
                host.Clear();
                var choice = new DropdownField("Choose", new System.Collections.Generic.List<string> { "One", "Two" }, 0);
                var button = new Button { text = "Other focus" };
                host.Add(choice);
                host.Add(button);
                RiseOn.Core.UIToolkitTheme.Apply(root, true);
                yield return new WaitForSecondsRealtime(0.1f);
                button.Focus();
                Assert.That(root.panel.focusController.focusedElement, Is.SameAs(button));
                var input = choice.Q(className: "unity-base-popup-field__input");
                var position = input.worldBound.center;
                using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = position })) input.SendEvent(move);
                using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = position, button = 0 })) input.SendEvent(down);
                yield return new WaitForSecondsRealtime(0.1f);
                using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = position, button = 0 })) input.SendEvent(up);
                var menu = root.panel.visualTree.Q(className: "unity-base-dropdown");
                Assert.That(menu, Is.Not.Null, "A pointer click must open the actual DropdownField menu.");
                Assert.That((Color32)menu.Q(className: "unity-base-dropdown__container-outer").resolvedStyle.backgroundColor, Is.EqualTo(new Color32(51, 64, 83, 255)));
            } finally {
                panel.targetTexture = null;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator OpenDropdownKeepsItsViewThemeAcrossSharedPanelAndLifetime() {
            ConsentEditorDialog.UsStates(false, _ => { });
            var host = ConsentTestView.Document().rootVisualElement.Q("consent-card");
            var document = ConsentTestView.Document();
            var root = document.rootVisualElement.Q("consent-form");
            var panel = document.panelSettings;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            var target = new RenderTexture(360, 380, 24);
            var sibling = new VisualElement();
            var siblingChoice = new DropdownField(new System.Collections.Generic.List<string> { "Other", "View" }, 0);
            sibling.Add(siblingChoice);
            try {
                panel.targetTexture = target;
                host.Clear();
                var choice = new DropdownField("Choose", new System.Collections.Generic.List<string> { "One", "Two", "Three" }, 0);
                host.Add(choice);
                root.panel.visualTree.Add(sibling);
                sibling.style.position = Position.Absolute;
                sibling.style.top = 0;
                foreach (var dark in new[] { false, true }) {
                    root.EnableInClassList("riseon-dark", dark);
                    root.EnableInClassList("riseon-light", !dark);
                    RiseOn.Core.UIToolkitTheme.Apply(root, dark);
                    RiseOn.Core.UIToolkitTheme.Apply(root, dark);
                    RiseOn.Core.UIToolkitTheme.Apply(sibling, !dark);
                    yield return new WaitForSecondsRealtime(0.1f);
                    choice.Focus();
                    Submit(choice);
                    yield return new WaitForSecondsRealtime(0.1f);
                    var menu = root.panel.visualTree.Q(className: "unity-base-dropdown");
                    Assert.That(menu, Is.Not.Null, "The actual built-in menu must be open.");
                    Assert.That(root.Contains(menu), Is.False, "The fixture must exercise Unity's panel overlay.");
                    Assert.That(root.panel.visualTree.ClassListContains("riseon-controls"), Is.False);
                    CheckMenu(menu, dark);
                    var inner = menu.Q<ScrollView>().contentContainer;
                    using (var next = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down)) inner.SendEvent(next);
                    yield return null;
                    CheckMenu(menu, dark, true);
                    var output = System.Environment.GetEnvironmentVariable("G_SWEEP_SHOTS");
                    if (!string.IsNullOrEmpty(output)) Capture(target, output, $"popup-{dark}.png");
                    RiseOn.Core.UIToolkitTheme.Apply(root, !dark);
                    yield return null;
                    CheckMenu(menu, !dark, true);
                    using (var cancel = NavigationCancelEvent.GetPooled()) inner.SendEvent(cancel);
                    yield return null;
                    Assert.That(menu.panel, Is.Null);
                    Assert.That(menu.ClassListContains("riseon-controls"), Is.False);
                    siblingChoice.Focus();
                    Submit(siblingChoice);
                    yield return new WaitForSecondsRealtime(0.1f);
                    var otherMenu = root.panel.visualTree.Q(className: "unity-base-dropdown");
                    CheckMenu(otherMenu, !dark);
                    root.RemoveFromHierarchy();
                    yield return null;
                    CheckMenu(otherMenu, !dark);
                    using (var cancel = NavigationCancelEvent.GetPooled()) otherMenu.Q<ScrollView>().contentContainer.SendEvent(cancel);
                    // Restore the document to the same panel after detaching its root.
                    sibling.panel.visualTree.Add(root);
                    yield return null;
                }
                choice.Focus();
                Submit(choice);
                yield return new WaitForSecondsRealtime(0.1f);
                var lastMenu = root.panel.visualTree.Q(className: "unity-base-dropdown");
                Assert.That(lastMenu.ClassListContains("riseon-controls"), Is.True);
                root.RemoveFromHierarchy();
                yield return null;
                Assert.That(lastMenu.panel, Is.Null, "Unity closes a menu when its owner detaches.");
                Assert.That(lastMenu.ClassListContains("riseon-controls"), Is.False);
            } finally {
                sibling.RemoveFromHierarchy();
                panel.targetTexture = null;
                Object.Destroy(target);
            }

            static void Submit(VisualElement element) {
                using var submit = NavigationSubmitEvent.GetPooled();
                element.SendEvent(submit);
            }

            static void CheckMenu(VisualElement menu, bool dark, bool expectHover = false) {
                Assert.That(menu, Is.Not.Null);
                var control = dark ? new Color32(51, 64, 83, 255) : new Color32(235, 241, 252, 255);
                var text = dark ? new Color32(238, 238, 240, 255) : new Color32(25, 25, 25, 255);
                var hover = dark ? new Color32(67, 83, 106, 255) : new Color32(210, 225, 247, 255);
                Assert.That((Color32)menu.Q(className: "unity-base-dropdown__container-outer").resolvedStyle.backgroundColor, Is.EqualTo(control));
                Assert.That((Color32)menu.Q(className: "unity-base-dropdown__container-inner").resolvedStyle.backgroundColor, Is.EqualTo(control));
                var items = menu.Query(className: "unity-base-dropdown__item").ToList();
                Assert.That(items.Count, Is.GreaterThanOrEqualTo(2));
                var hovered = items.Count(item => ((Color32)item.resolvedStyle.backgroundColor).Equals(hover));
                if (expectHover) Assert.That(hovered, Is.EqualTo(1), "Keyboard selection must use the hover palette.");
                foreach (var item in items) {
                    Assert.That((Color32)item.resolvedStyle.backgroundColor, Is.EqualTo(control).Or.EqualTo(hover));
                    Assert.That((Color32)item.Q<Label>().resolvedStyle.color, Is.EqualTo(text));
                }
            }

            static void Capture(RenderTexture target, string output, string name) {
                System.IO.Directory.CreateDirectory(output);
                var previous = RenderTexture.active;
                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try {
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    texture.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, name), texture.EncodeToPNG());
                } finally {
                    RenderTexture.active = previous;
                    Object.Destroy(texture);
                }
            }
        }

        [UnityTest]
        public IEnumerator LearnMoreAnimatesLayoutBothWaysAndCanReverseWhileRunning() {
            ConsentEditorDialog.Gdpr(() => { }, () => { });
            var host = ConsentTestView.Document().rootVisualElement.Q("consent-card");
            var panel = ConsentTestView.Document().panelSettings;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            var target = new RenderTexture(300, 1000, 24);
            try {
                panel.targetTexture = target;
                yield return new WaitForSecondsRealtime(0.35f);
                var details = host.Q<Label>("consent-details");
                var button = host.Query<Button>().ToList().Single(item => item.text is "Learn more");
                var collapsedHeight = host.worldBound.height;
                Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Submit(button);
                Assert.That(details.resolvedStyle.opacity, Is.Zero);
                yield return ObserveMotion(host, details, collapsedHeight, true);
                var expandedHeight = host.worldBound.height;
                var measuredHeight = details.MeasureTextSize(details.text, details.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
                Assert.That(details.resolvedStyle.opacity, Is.EqualTo(1).Within(0.01f));
                Assert.That(details.resolvedStyle.height, Is.EqualTo(measuredHeight).Within(0.5f));
                Assert.That(expandedHeight - collapsedHeight, Is.EqualTo(details.worldBound.height + details.resolvedStyle.marginBottom * details.worldTransform.lossyScale.y).Within(1));
                panel.scale = 0.8f;
                yield return new WaitForSecondsRealtime(0.05f);
                measuredHeight = details.MeasureTextSize(details.text, details.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
                Assert.That(details.resolvedStyle.height, Is.EqualTo(measuredHeight).Within(0.5f), "Expanded text must reflow when the viewport changes.");
                panel.scale = 1;
                yield return new WaitForSecondsRealtime(0.05f);
                Submit(button);
                Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                yield return ObserveMotion(host, details, collapsedHeight, false);
                Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(host.worldBound.height, Is.EqualTo(collapsedHeight).Within(1));
                Submit(button);
                yield return new WaitForSecondsRealtime(0.04f);
                var partial = details.resolvedStyle.opacity;
                Assert.That(partial, Is.InRange(0.001f, 0.999f));
                Submit(button);
                Assert.That(details.style.opacity.value, Is.EqualTo(partial).Within(0.01f));
                yield return new WaitForSecondsRealtime(0.03f);
                Submit(button);
                yield return Finish(details, true);
                Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(details.resolvedStyle.opacity, Is.EqualTo(1).Within(0.01f));
                Assert.That(host.worldBound.height, Is.EqualTo(expandedHeight).Within(1));
                Submit(button);
                Submit(button);
                Submit(button);
                yield return Finish(details, false);
                Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(host.worldBound.height, Is.EqualTo(collapsedHeight).Within(1));
            } finally {
                panel.targetTexture = null;
                Object.Destroy(target);
            }

            static void Submit(Button button) {
                button.Focus();
                using var submit = NavigationSubmitEvent.GetPooled();
                button.SendEvent(submit);
            }

            static IEnumerator Finish(Label details, bool opening) {
                var until = Time.realtimeSinceStartup + 1;
                while (Time.realtimeSinceStartup < until && (opening ? details.resolvedStyle.opacity < .999f : details.resolvedStyle.display is not DisplayStyle.None)) yield return null;
            }

            static IEnumerator ObserveMotion(VisualElement host, Label details, float collapsedHeight, bool opening) {
                var intermediate = false;
                var until = Time.realtimeSinceStartup + 0.3f;
                while (Time.realtimeSinceStartup < until) {
                    yield return null;
                    var opacity = details.resolvedStyle.opacity;
                    if (opacity <= 0.001f || opacity >= 0.999f) continue;
                    intermediate = true;
                    Assert.That(details.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                    Assert.That(host.worldBound.height - collapsedHeight, Is.EqualTo(details.worldBound.height + details.resolvedStyle.marginBottom * details.worldTransform.lossyScale.y).Within(1));
                    Debug.Log($"Learn more intermediate: opacity={opacity}, details={details.worldBound.height}, card={host.worldBound.height}");
                }
                Assert.That(intermediate, Is.True, "The details and card must pass through intermediate layout and opacity values.");
                yield return Finish(details, opening);
            }
        }
    }
}