using System;
using UnityEngine;

namespace RiseOn.Consent {
    internal static class ConsentTheme {
        internal static bool IsDark => (ConsentPlatform.Installed ?? throw new InvalidOperationException($"Consent theme has no platform bootstrap on {Application.platform}")).IsDark;
    }
}