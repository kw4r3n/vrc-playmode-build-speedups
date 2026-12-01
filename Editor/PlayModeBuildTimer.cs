using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase.Editor.BuildPipeline;
using Debug = UnityEngine.Debug;

namespace VrcPlayModeBuildSpeedups
{
    // Logs how long entering play mode took, split by the avatar build stages that usually dominate it
    // (NDMF's two hooks, VRCFury, and everything else), so the effect of a tool or setting can be measured.
    // Off by default. Toggle from Tools.
    [InitializeOnLoad]
    public static class PlayModeBuildTimer
    {
        private const string PrefKey = "VrcPlayModeBuildSpeedups.PlayModeBuildTimer";
        private const string MenuPath = "Tools/Kw4r3n/VRC Play Mode Build Speedups/Log Play Mode Build Time";

        // Marks sit between the callback orders of the stages they separate:
        // NDMF preprocess -11000, VRCFury -10000, NDMF optimize -1025.
        internal static readonly (int order, string stage)[] Marks =
        {
            (-11001, "start"),
            (-10001, "NDMF"),
            (-9999, "VRCFury"),
            (-1031, "other"),
            (-1023, "NDMF optimizing"),
            (int.MaxValue, "after"),
        };

        const string StateKey = PrefKey + ".Session";
        [System.Serializable] internal sealed class TimingState
        {
            public long start, lastMark;
            public bool building;
            public long buildTotal;
            public int avatars;
            public List<long> durations = new List<long>();
        }
        static TimingState Load()
        {
            var json = SessionState.GetString(StateKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var state = JsonUtility.FromJson<TimingState>(json);
                // Stale or malformed state would index out of range in Mark.
                return state != null && state.durations != null && state.durations.Count == Marks.Length ? state : null;
            }
            catch (System.ArgumentException) { return null; }
        }
        static void Save(TimingState state) => SessionState.SetString(StateKey, JsonUtility.ToJson(state));
        static long Now => Stopwatch.GetTimestamp();
        static long Milliseconds(long ticks) => ticks * 1000 / Stopwatch.Frequency;

        internal static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static PlayModeBuildTimer()
        {
            EditorApplication.playModeStateChanged += OnPlayModeState;
        }

        internal static void OnPlayModeState(PlayModeStateChange state)
        {
            if (!Enabled) return;
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                var timing = new TimingState { start = Now };
                for (var i = 0; i < Marks.Length; i++) timing.durations.Add(0);
                Save(timing);
            }
            else if (state == PlayModeStateChange.EnteredPlayMode)
            {
                var timing = Load();
                if (timing == null) return;
                SessionState.SetString(StateKey, "");
                var stages = string.Join(", ", Marks.Select((m, i) => m.stage + " " + Seconds(Milliseconds(timing.durations[i]))).Skip(1));
                var build = timing.avatars > 0 ? $" (avatar builds {timing.avatars}, total {Seconds(Milliseconds(timing.buildTotal))}: {stages})" : "";
                Debug.Log($"[PlayModeBuildTimer] Entered play mode in {Seconds(Milliseconds(Now - timing.start))}{build}");
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetString(StateKey, "");
            }
        }


        internal static void Mark(int order)
        {
            if (!Enabled || !EditorApplication.isPlayingOrWillChangePlaymode) return;
            var timing = Load();
            if (timing == null) return;
            var now = Now;
            var index = System.Array.FindIndex(Marks, m => m.order == order);
            if (index < 0) return;
            if (index == 0)
            {
                timing.building = true;
                timing.lastMark = now;
                timing.avatars++;
            }
            else if (timing.building)
            {
                var elapsed = now - timing.lastMark;
                timing.durations[index] += elapsed;
                timing.buildTotal += elapsed;
                timing.lastMark = now;
                if (index == Marks.Length - 1) timing.building = false;
            }
            Save(timing);
        }

        private static string Seconds(long ms) => $"{ms / 1000f:0.0}s";

        [MenuItem(MenuPath)]
        private static void Toggle() => Enabled = !Enabled;

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }

    public abstract class PlayModeBuildTimerMark : IVRCSDKPreprocessAvatarCallback
    {
        public abstract int callbackOrder { get; }

        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        {
            PlayModeBuildTimer.Mark(callbackOrder);
            return true;
        }
    }

    public class PlayModeBuildTimerMarkBeforeNdmf : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[0].order; }
    public class PlayModeBuildTimerMarkAfterNdmf : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[1].order; }
    public class PlayModeBuildTimerMarkAfterVrcfury : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[2].order; }
    public class PlayModeBuildTimerMarkBeforeOptimizing : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[3].order; }
    public class PlayModeBuildTimerMarkAfterOptimizing : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[4].order; }
    public class PlayModeBuildTimerMarkEnd : PlayModeBuildTimerMark { public override int callbackOrder => PlayModeBuildTimer.Marks[5].order; }
}
