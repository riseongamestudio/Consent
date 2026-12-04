using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent {
    /// <summary>
    /// The project's notice prefab, selected in Consent settings, with its UIDocument and PanelSettings on the root.<br/>
    /// Complete ShowAsync only after Continue and the exit animation; honor cancellation without accepting the notice.<br/>
    /// The pack creates and destroys the instance, preserves its styles, and updates riseon-light/riseon-dark classes as the platform theme changes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class ConsentNoticeView : MonoBehaviour {
        private bool? dark;
        private VisualElement themedRoot;
        private float nextThemeCheck;

        protected virtual void OnEnable() {
            dark = null;
            nextThemeCheck = 0;
        }

        protected UIDocument Document => GetComponent<UIDocument>();

        public abstract UniTask ShowAsync(ConsentNotice notice, CancellationToken cancellationToken);

        protected virtual void Update() {
            if (Time.unscaledTime < nextThemeCheck) return;
            nextThemeCheck = Time.unscaledTime + 0.25f;
            RefreshTheme();
        }

        internal void RefreshTheme() {
            var root = Document.rootVisualElement;
            var current = ConsentTheme.IsDark;
            if (dark == current && themedRoot == root) return;
            dark = current;
            themedRoot = root;
            root.EnableInClassList("riseon-dark", current);
            root.EnableInClassList("riseon-light", !current);
        }
    }
}