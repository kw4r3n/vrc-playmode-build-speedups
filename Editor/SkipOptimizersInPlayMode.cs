using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;

namespace VrcPlayModeBuildSpeedups
{
    // Play-mode test builds don't need final-quality optimization, and AAO Trace and Optimize plus
    // Avatar Compressor can add more than ten seconds to every build. Strip them from the avatar being
    // built when entering play mode; uploads (edit mode) always keep them. With them gone,
    // SkipNdmfOptimizingInPlayMode can also skip NDMF's optimizing phase. Toggle from Tools.
    public class SkipOptimizersInPlayMode : IVRCSDKPreprocessAvatarCallback
    {
        private const string PrefKey = "VrcPlayModeBuildSpeedups.SkipOptimizersInPlayMode";
        private const string MenuPath = "Tools/Kw4r3n/VRC Play Mode Build Speedups/Skip Optimizers In Play Mode";

        private static readonly string[] OptimizerTypes =
        {
            "Anatawa12.AvatarOptimizer.TraceAndOptimize",
            "dev.limitex.avatar.compressor.TextureCompressor",
        };

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        // Before NDMF's preprocess hook (-11000), which is where these components are consumed.
        public int callbackOrder => -11100;

        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        {
            if (!Enabled || !EditorApplication.isPlayingOrWillChangePlaymode) return true;

            var components = avatarGameObject.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).ToList();
            var stripped = components
                .Where(c => OptimizerTypes.Contains(c.GetType().FullName))
                .ToList();
            var strippedNames = stripped.Select(c => c.GetType().Name).ToArray();
            foreach (var component in stripped) Object.DestroyImmediate(component);

            if (stripped.Count > 0)
                Debug.Log($"[SkipOptimizersInPlayMode] Skipped {string.Join(", ", strippedNames)} on {avatarGameObject.name}");

            // Any AAO component left keeps the whole AAO plugin running, which costs an extra animator rebuild.
            var remainingAao = components.Where(c => c != null && (c.GetType().Namespace == "Anatawa12.AvatarOptimizer" || c.GetType().Namespace?.StartsWith("Anatawa12.AvatarOptimizer.", System.StringComparison.Ordinal) == true)).ToList();
            if (remainingAao.Count > 0)
                Debug.Log($"[SkipOptimizersInPlayMode] AAO stays active because of {string.Join(", ", remainingAao.Select(c => $"{c.GetType().Name} on {c.name}"))}");
            return true;
        }

        // Keep RemoveMeshByBlendShape: current weights do not prove equivalent
        // geometry after later animation, prefab overrides or inverted selections.

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Debug.Log($"[SkipOptimizersInPlayMode] {(Enabled ? "enabled" : "disabled")}");
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }
}
