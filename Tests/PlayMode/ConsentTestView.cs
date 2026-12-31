using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Tests {
    internal static class ConsentTestView {
        internal static UIDocument Document() {
            return Object.FindObjectsByType<UIDocument>().Single(value => value.name == "RiseOn Platform Stand-ins");
        }
    }
}