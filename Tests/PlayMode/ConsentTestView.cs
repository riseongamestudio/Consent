using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Consent.Tests {
    internal static class ConsentTestView {
        internal static UIDocument Document() {
            var document = Object.FindObjectsByType<UIDocument>().Single(value => value.name == "RiseOn Platform Stand-ins");
            foreach (var component in document.GetComponents<Behaviour>()) if (component.GetType().Name == "StandInSurface") component.enabled = false;
            return document;
        }
    }
}