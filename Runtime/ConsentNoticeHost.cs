using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent {
    internal static class ConsentNoticeHost {
        internal static async UniTask ShowAsync(ConsentNoticeView prefab, ConsentNotice notice, int sortingOrder) {
            var source = prefab.GetComponent<UIDocument>();
            if (prefab.transform.parent || !prefab.enabled || !source || !source.enabled || !source.panelSettings) {
                throw new InvalidOperationException("Consent notice needs an enabled view and UIDocument with PanelSettings on its prefab root.");
            }

            var staging = new GameObject("Consent Notice");
            staging.SetActive(false);
            ConsentNoticeView instance = null;
            PanelSettings panel = null;
            try {
                UnityEngine.Object.DontDestroyOnLoad(staging);
                instance = UnityEngine.Object.Instantiate(prefab, staging.transform);
                var document = instance.GetComponent<UIDocument>();
                panel = UnityEngine.Object.Instantiate(source.panelSettings);
                panel.sortingOrder = sortingOrder;
                document.panelSettings = panel;
                instance.gameObject.SetActive(true);
                staging.SetActive(true);
                instance.RefreshTheme();
                using var canceled = CancellationTokenSource.CreateLinkedTokenSource(instance.destroyCancellationToken, Application.exitCancellationToken);
                await instance.ShowAsync(notice, canceled.Token).AttachExternalCancellation(canceled.Token);
            } finally {
                await UniTask.SwitchToMainThread();
                UnityEngine.Object.Destroy(staging);
                if (panel) UnityEngine.Object.Destroy(panel);
            }
        }
    }
}