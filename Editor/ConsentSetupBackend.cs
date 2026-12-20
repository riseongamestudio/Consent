using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Consent.Editor {
    internal sealed class ConsentSetupBackend : IConsentSetupBackend {
        internal const string SettingsPath = "Assets/RiseOn/Consent/Resources/" + ConsentSettings.ResourceName + ".asset";
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public string State => AuthoringState();

        internal static string AuthoringState() {
            var settings = SettingsAssetUtility.Find<ConsentSettings>(ConsentSettings.ResourceName);
            return Hash(Encoding.UTF8.GetBytes((settings ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(settings)) + "\n" + EditorJsonUtility.ToJson(settings) : "absent") + "\n" + FileHash(SettingsPath) + ":" + FileHash(SettingsPath + ".meta")));
        }

        public List<FileChange> Preview(string id) {
            var settings = SettingsAssetUtility.Find<ConsentSettings>(ConsentSettings.ResourceName);
            if (id == ConsentSetupAction.Create) {
                if (settings)
                    return new List<FileChange>();
                RequireFree(SettingsPath);
                var create = new List<FileChange> { Change(SettingsPath, null, "create") };
                AddMetadata(create, SettingsPath);
                return create.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
            }
            if (!settings)
                throw new InvalidOperationException("Create Consent settings before validating them.");
            var issues = ConsentChecks.MobileIssues().Where(issue => issue.Blocking).Select(issue => issue.Message).ToArray();
            if (issues.Length > 0)
                throw new InvalidOperationException("Consent settings are invalid:\n- " + string.Join("\n- ", issues));
            return new List<FileChange>();
        }

        public void Apply(string id) {
            IssueService.RequireMutation();
            if (id == ConsentSetupAction.Create) {
                ConsentSettingsProvider.LoadOrCreate();
                return;
            }
            _ = Preview(ConsentSetupAction.Validate);
        }

        public List<FileChange> Readback(List<FileChange> changes) => changes.Select(change => {
            if (!File.Exists(change.path))
                throw new IOException("A planned output was not written.");
            return new FileChange(change.path, change.beforeHash, FileHash(change.path), change.operation);
        }).ToList();
        static void RequireFree(string path) {
            if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("A Consent settings path is occupied. Resolve it before creating settings.");
        }
        static FileChange Change(string path, string after, string operation) => new(path, FileHash(path), after, operation);
        static string FileHash(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : "";
        internal static string Hash(byte[] bytes) {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        static void AddMetadata(List<FileChange> changes, string output) {
            var path = output;
            while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                if (!File.Exists(path + ".meta") && !changes.Any(change => change.path == path + ".meta"))
                    changes.Add(Change(path + ".meta", null, "create"));
                path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
            }
        }
    }
}