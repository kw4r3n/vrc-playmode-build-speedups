using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;
using Object = UnityEngine.Object;

namespace VrcPlayModeBuildSpeedups
{
    // An optional approximation for play-mode previews. Components are checked
    // before NDMF transforms them and again before ending the build. Unknown
    // plugins may still differ; disable this option when checking final behavior.
    public class CaptureNdmfOptimizingBlocker : IVRCSDKPreprocessAvatarCallback
    {
        public int callbackOrder => -11002;
        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        { SkipNdmfOptimizingInPlayMode.CaptureBlocker(avatarGameObject); return true; }
    }

    public class SkipNdmfOptimizingInPlayMode : IVRCSDKPreprocessAvatarCallback
    {
        private const string PrefKey = "VrcPlayModeBuildSpeedups.SkipNdmfOptimizingInPlayMode";
        private const string MenuPath = "Tools/Kw4r3n/VRC Play Mode Build Speedups/Skip NDMF Optimizing In Play Mode";

        // Plugins with optimizing-phase passes that act on their own components.
        private static readonly string[] OptimizingPluginNamespaces =
        {
            "Anatawa12.AvatarOptimizer",
            "dev.limitex.avatar.compressor",
            "net.rs64",
            "jp.lilxyzw",
            "KRT.VRCQuestTools",
            "Prefabulous.Universal",
            "Meshia",
            "Aoyon",
            "com.aoyon",
            "Unisaki",
            "jp.unisakistudio",
            "MantisLODEditor",
        };

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameObject, object> EarlyBlockers = new System.Runtime.CompilerServices.ConditionalWeakTable<GameObject, object>();
        static readonly object BlockerMarker = new object();
        const BindingFlags InstanceAny = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static bool InNamespace(string ns, string prefix) => ns != null && (ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal));
        static MonoBehaviour FindBlocker(GameObject avatar) => avatar.GetComponentsInChildren<MonoBehaviour>(true)
            .FirstOrDefault(c => c != null && OptimizingPluginNamespaces.Any(n => InNamespace(c.GetType().Namespace, n)));
        internal static void CaptureBlocker(GameObject avatar)
        {
            if (!Enabled || !EditorApplication.isPlayingOrWillChangePlaymode) return;
            EarlyBlockers.Remove(avatar);
            if (FindBlocker(avatar) != null) EarlyBlockers.Add(avatar, BlockerMarker);
        }

        static bool inspectedPlugins;
        static readonly System.Collections.Generic.HashSet<string> WarnedPlugins = new System.Collections.Generic.HashSet<string>();
        internal static void WarnForUnverifiedPlugins(System.Collections.Generic.IEnumerable<Type> types)
        {
            foreach (var type in types ?? Enumerable.Empty<Type>())
            {
                if (type == null) continue;
                var ns = type.Namespace;
                var known = InNamespace(ns, "nadena.dev.ndmf") || InNamespace(ns, "nadena.dev.modular_avatar") ||
                    OptimizingPluginNamespaces.Any(n => InNamespace(ns, n));
                var name = type.FullName ?? type.Name;
                if (!known && WarnedPlugins.Add(name))
                    Debug.LogWarning("[SkipNdmfOptimizingInPlayMode] Unverified NDMF plugin " + name +
                        ": its late-pass behavior is unknown. Disable this skip option when checking final behavior.");
            }
        }
        internal static void InspectExportedPlugins()
        {
            if (inspectedPlugins) return;
            inspectedPlugins = true;
            try
            {
                // Enumerate exported types only. Do not instantiate/configure a second
                // resolver or use this global list to block all avatars in a project.
                var resolver = Type.GetType("nadena.dev.ndmf.PluginResolver, nadena.dev.ndmf");
                var method = resolver?.GetMethod("FindPluginTypes", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
                var types = method?.Invoke(null, null) as System.Collections.Generic.IEnumerable<Type>;
                if (types == null)
                    Debug.LogWarning("[SkipNdmfOptimizingInPlayMode] Plugin discovery unavailable: PluginResolver.FindPluginTypes not found");
                else WarnForUnverifiedPlugins(types);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SkipNdmfOptimizingInPlayMode] Plugin discovery unavailable: " + ex.GetBaseException().Message);
            }
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        // After VRCFury (-10000) and ThiccWater (-9000), just before NDMF's optimize hook (-1025).
        public int callbackOrder => -1030;

        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        {
            if (!Enabled || !EditorApplication.isPlayingOrWillChangePlaymode) return true;

            var holderType = Type.GetType("nadena.dev.ndmf.VRChat.ContextHolder, nadena.dev.ndmf.vrchat");
            // NDMF isn't installed (a VRCFury-only project), so there is no NDMF build to end.
            if (holderType == null && !AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "nadena.dev.ndmf")) return true;
            var contextField = holderType?.GetField("context", InstanceAny);
            var holder = holderType != null ? avatarGameObject.GetComponent(holderType) : null;
            // NDMF didn't start a build on this avatar (Apply On Play is off, for one).
            if (holderType != null && holder == null) return true;
            var blocker = FindBlocker(avatarGameObject);
            if (blocker != null || EarlyBlockers.TryGetValue(avatarGameObject, out _))
            {
                EarlyBlockers.Remove(avatarGameObject);
                return true;
            }
            var context = holder != null ? contextField?.GetValue(holder) : null;
            var finish = context?.GetType().GetMethod("Finish", InstanceAny, null, Type.EmptyTypes, null);
            var successful = context?.GetType().GetProperty("Successful", InstanceAny);
            if (finish == null || successful == null || !successful.CanRead || successful.PropertyType != typeof(bool))
            {
                Debug.LogWarning("[SkipNdmfOptimizingInPlayMode] NDMF internals changed; running the optimizing phase");
                return true;
            }

            InspectExportedPlugins();

            // The same cleanup BuildFrameworkOptimizeHook does after the optimizing phase; it then finds no
            // holder and returns early.
            try { finish.Invoke(context, null); }
            catch (Exception ex)
            {
                // Finish can mutate context before throwing. Continuing the same
                // build is unsafe; fail it explicitly instead of pretending to recover.
                Debug.LogError("[SkipNdmfOptimizingInPlayMode] NDMF Finish failed: " + ex.GetBaseException().Message);
                return false;
            }
            Object.DestroyImmediate(holder);
            Debug.Log($"[SkipNdmfOptimizingInPlayMode] Skipped NDMF Optimizing and PlatformFinish on {avatarGameObject.name}");
            return (bool)successful.GetValue(context);
        }

        [MenuItem(MenuPath)]
        private static void Toggle() => Enabled = !Enabled;

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }
}
