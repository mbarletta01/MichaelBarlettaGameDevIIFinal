using System;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Main menu scene list and the menu scene. Scene names, so each must be in Build Profiles > Scene List.
    /// </summary>
    [CreateAssetMenu(fileName = "SceneCatalog", menuName = "GarlicGame/Scene Catalog")]
    public class SceneCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Shown on the button.")]
            public string Label;
            [Tooltip("Scene name, without folders or the .unity extension.")]
            public string SceneName;
            [TextArea, Tooltip("One line shown under the button.")]
            public string Description;
        }

        [SerializeField] private string menuSceneName = "MainMenu";
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public string MenuSceneName => menuSceneName;
        public Entry[] Entries => entries;
    }
}
