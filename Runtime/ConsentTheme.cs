using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RiseOn.Consent {
    internal static class ConsentTheme {
        internal static bool IsDark {
            get {
#if UNITY_EDITOR
                if (Application.isEditor) return UnityEditor.EditorGUIUtility.isProSkin;
#endif
                switch (Application.platform) {
                    case RuntimePlatform.Android:
                        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        using (var resources = activity.Call<AndroidJavaObject>("getResources"))
                        using (var configuration = resources.Call<AndroidJavaObject>("getConfiguration")) {
                            return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
                        }
                    case RuntimePlatform.IPhonePlayer:
                        return ROConsentIsDark();
                    default:
                        throw new PlatformNotSupportedException($"Consent theme is unavailable on {Application.platform}");
                }
            }
        }

        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool ROConsentIsDark();
    }
}