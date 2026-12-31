using System;
using System.Threading.Tasks;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Platforms.Editor {
    internal sealed class ConsentFormStandIn : PlatformStandIn {
        private Task completed;
        internal VisualElement Card { get; private set; }
        internal bool Closing { get; private set; }
        protected override Place Position => Place.Center;
        protected override float Width => 440;
        protected override bool ScrollsToFit => true;
        protected override float Dim => .4f;
        protected override float CornerRadius => 6;
        protected override Color Background => Color.white;

        internal void Build(string title, string message) {
            Card = new VisualElement { name = "consent-card" };
            Card.AddToClassList("card");
            var heading = new Label(title);
            heading.AddToClassList("title");
            Card.Add(heading);
            if (!string.IsNullOrEmpty(message)) {
                var body = new Label(message);
                body.AddToClassList("message");
                Card.Add(body);
            }
            completed = ShowAsync().AsTask();
        }

        protected override VisualElement Draw() {
            var page = new VisualElement { name = "consent-form" };
            var sheet = Resources.Load<StyleSheet>("ConsentDialog");
            if (sheet == null) throw new InvalidOperationException("Consent's form stylesheet is missing.");
            page.style.flexShrink = 1;
            page.style.width = Length.Percent(100);
            page.styleSheets.Add(sheet);
            RiseOn.Core.UIToolkitTheme.Apply(page, false);
            page.RegisterCallback<NavigationMoveEvent>(e => {
                if (e.direction is NavigationMoveEvent.Direction.None) return;
                var controls = Card.Query<VisualElement>().Where(element => element is UnityEngine.UIElements.Button or Toggle).ToList();
                var focused = Card.focusController.focusedElement as VisualElement;
                var current = controls.FindIndex(control => control == focused || control.Contains(focused));
                var backward = e.direction is NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Previous;
                if (controls.Count > 0) controls[current < 0 ? backward ? controls.Count - 1 : 0 : (current + (backward ? controls.Count - 1 : 1)) % controls.Count].Focus();
                page.focusController.IgnoreEvent(e);
                e.StopImmediatePropagation();
            });
            page.AddToClassList("riseon-light");
            Card.style.width = StyleKeyword.Auto;
            Card.style.maxWidth = Length.Percent(100);
            Card.style.alignSelf = Align.Stretch;
            page.Add(Card);
            return page;
        }

        internal void FocusFirst() {
            var children = Card.Children().ToArray();
            var scroll = new ScrollView(ScrollViewMode.Vertical) {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden
            };
            scroll.style.flexShrink = 1;
            EnableMouseScrolling(scroll);
            var footer = new VisualElement();
            footer.style.flexShrink = 0;
            foreach (var child in children) {
                if (child.ClassListContains("consent-choice")) footer.Add(child);
                else scroll.Add(child);
            }
            Card.Add(scroll);
            Card.Add(footer);
            Card.style.flexShrink = 1;
            Card.RegisterCallback<GeometryChangedEvent>(_ => {
                if (Card.panel == null) return;
                var height = Card.panel.visualTree.layout.height;
                Card.style.maxHeight = Mathf.Max(100, height - 48);
                var padding = height < 450 ? 16 : 24;
                Pad(Card, padding, padding);
            });
            Card.schedule.Execute(() => Card.Q<Button>()?.Focus()).ExecuteLater(20);
        }

        internal void Close(Action picked) {
            if (Closing) return;
            Closing = true;
            base.Close();
            Finish().Forget();
            async UniTaskVoid Finish() { await completed; picked?.Invoke(); }
        }
    }
}