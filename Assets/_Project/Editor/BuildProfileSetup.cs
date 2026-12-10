using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// GarlicGame > Build > Create Build Profiles: three profiles for the current platform (Assets/Settings/Build Profiles).
    /// Re-running fixes existing ones.
    ///   Development        debug tools, profiler-friendly, all scenes
    ///   Playtest Internal  release + debug tools (GARLIC_DEBUG_TOOLS), all scenes
    ///   Playtest Public    release, no debug tools, menu + playtest rooms
    /// </summary>
    public static class BuildProfileSetup
    {
        private const string Folder = "Assets/Settings/Build Profiles";
        private const string DebugDefine = "GARLIC_DEBUG_TOOLS";

        [MenuItem("GarlicGame/Build/Create Build Profiles")]
        public static void CreateForThisPlatform()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string platform = target == BuildTarget.StandaloneOSX ? "macOS"
                : target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows ? "Windows"
                : target == BuildTarget.StandaloneLinux64 ? "Linux" : null;
            if (platform == null)
            {
                Debug.LogError($"Build profiles: the Editor is set to {target}; switch to Windows, macOS or Linux first.");
                return;
            }
            var module = BuildProfile.GetInstalledPlatformModules().FirstOrDefault(m => m.displayName == platform);
            if (string.IsNullOrEmpty(module.displayName))
            {
                Debug.LogError($"Build profiles: the {platform} build support module isn't installed (Unity Hub > Installs > Add modules).");
                return;
            }

            EditorBuildSettingsScene[] publicScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && (s.path.Contains("/MainMenu.unity") || s.path.Contains("/Rooms/Playtest/"))).ToArray();

            Configure(Get(module.platformGuid, $"{platform} - Development"), development: true, debugTools: false, scenes: null);
            Configure(Get(module.platformGuid, $"{platform} - Playtest Internal"), development: false, debugTools: true, scenes: null);
            Configure(Get(module.platformGuid, $"{platform} - Playtest Public"), development: false, debugTools: false, scenes: publicScenes);
            AssetDatabase.SaveAssets();
            Debug.Log($"Build profiles ready for {platform} in {Folder}: Development, Playtest Internal, Playtest Public " +
                      $"(public build: {publicScenes.Length} scenes). Open File > Build Profiles to build.");
        }

        private static BuildProfile Get(GUID platform, string name)
        {
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            if (existing != null) return existing;
            // No callback: Unity only accepts persistent listeners here.
            BuildProfile made = BuildProfile.CreateBuildProfile(platform, name, null);
            string madeAt = AssetDatabase.GetAssetPath(made);
            if (madeAt != path) AssetDatabase.MoveAsset(madeAt, path);
            return AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
        }

        /// <param name="scenes">null = Build Settings scene list.</param>
        private static void Configure(BuildProfile profile, bool development, bool debugTools, EditorBuildSettingsScene[] scenes)
        {
            profile.scriptingDefines = debugTools ? new[] { DebugDefine } : new string[0];
            profile.overrideGlobalScenes = scenes != null;
            if (scenes != null) profile.scenes = scenes;

            var so = new SerializedObject(profile);
            SerializedProperty dev = so.FindProperty("m_PlatformBuildProfile.m_Development");
            if (dev != null) dev.boolValue = development;
            else Debug.LogWarning($"{profile.name}: couldn't set Development Build; tick it by hand in File > Build Profiles.");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }
    }
}
