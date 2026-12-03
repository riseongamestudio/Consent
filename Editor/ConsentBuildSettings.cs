using RiseOn.Utils.Editor;

namespace RiseOn.Consent.Editor {
    /// <summary>The project's consent configuration for other packs' Editor and build checks.</summary>
    public static class ConsentBuildSettings {
        /// <summary>Whether the project is child-directed; false before a settings asset exists, matching the runtime default.</summary>
        public static bool ChildDirected {
            get {
                var settings = SettingsAssetUtils.Find<ConsentSettings>(ConsentSettings.ResourceName);
                return settings && settings.ChildDirected;
            }
        }
    }
}