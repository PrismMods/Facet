using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
#if ML
using MelonLoader;

[assembly: MelonInfo(typeof(Facet.Mod.FacetMelon), "Facet Gallery", "0.2.1", "PrismMods")]
// No game named: MelonLoader loads a mod with no MelonGame attribute into every game.
#else
using UnityModManagerNet;
#endif

namespace Facet.Mod
{
    // The only place that names a loader. Facet types are touched in NoInlining methods only, so
    // Load itself can run before Facet.0.2.dll has resolved.
    public static class Main
    {
        static string _log, _dir;
        static bool _auto, _started;

        internal static string LogPath => _log;
        /// The autotest is armed for this run.
        internal static bool Auto => _auto;

        internal static void Log(string s)
        {
            try { File.AppendAllText(_log, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\n"); } catch { }
        }

#if !ML
        public static bool Load(UnityModManager.ModEntry e)
        {
            Init(e.Path, e.Path, "gallery.log", "autotest");
            e.OnUpdate = (m, dt) => Tick();
            return true;
        }
#endif

        // dir holds the Facet.*.dll fallback; data holds the log and the autotest trigger.
        internal static void Init(string dir, string data, string logName, string triggerName)
        {
            _dir = dir;
            Directory.CreateDirectory(data);
            _log = Path.Combine(data, logName);
            _auto = File.Exists(Path.Combine(data, triggerName));
            AppDomain.CurrentDomain.AssemblyResolve += (s, a) =>
            {
                var n = new AssemblyName(a.Name).Name;
                if (!n.StartsWith("Facet.")) return null;
                Log("AssemblyResolve fallback for " + n);
                var p = Path.Combine(_dir, n + ".dll");
                return File.Exists(p) ? Assembly.LoadFrom(p) : null;
            };
            Log("Facet.Mod loaded");
            // 7th Beat Games' modding rules: the game's own log must say it is modded.
            Debug.Log("This game is modded (Facet Gallery).");
        }

        internal static void Tick()
        {
            if (_auto)
            {
                if (_started || Time.frameCount < 60) return;
                _started = true;
                Start();
            }
            else if (UnityEngine.Input.GetKeyDown(KeyCode.F8)) Toggle();
            Frame();
        }

        // The host's per-frame duties, in Facet's order: Escape closes the topmost window, the undo chord undoes once
        // for every mod, then the editor's keys; the wheel is polled because a runtime panel does not reliably receive
        // WheelEvent.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Frame()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) Facet.Input.HandleEscape();
            if (GalleryEditor.HostKeys) Undo();
            GalleryEditor.PollKeys();
            Facet.Input.TickWheel(UnityEngine.Input.mousePosition, UnityEngine.Input.mouseScrollDelta.y);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Undo()
        {
            bool ctrl = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)
                || UnityEngine.Input.GetKey(KeyCode.LeftCommand) || UnityEngine.Input.GetKey(KeyCode.RightCommand);
            if (!ctrl) return;
            bool shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            Facet.Input.HandleUndo(true, shift, UnityEngine.Input.GetKeyDown(KeyCode.Z), UnityEngine.Input.GetKeyDown(KeyCode.Y));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Start()
        {
            new GameObject("FacetAutoTest").AddComponent<AutoTest>();
            Log("autotest armed");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Toggle()
        {
            if (Gallery.Surface != null && Gallery.Surface.Visible) Gallery.Close(); else Gallery.Open();
        }
    }
#if ML
    public class FacetMelon : MelonMod
    {
        public override void OnInitializeMelon()
        {
            // MelonLoader already loaded UserLibs/Facet.0.2.dll; the log and trigger live in UserData/Facet.
            Main.Init(MelonLoader.Utils.MelonEnvironment.UserLibsDirectory, Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "Facet"), "gallery.log", "autotest");
        }

        public override void OnUpdate() => Main.Tick();
    }
#endif
}
