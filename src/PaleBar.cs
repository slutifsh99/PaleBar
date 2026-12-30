using System;
using System.Collections.Generic;
using Modding;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;
using Scenes = UnityEngine.SceneManagement.SceneManager;
using Obj = UnityEngine.Object;

namespace PaleBar
{
    public sealed class Settings
    {
        public bool Visible = true;
        public bool AtTop;
        public int Size;
    }

    public sealed class PaleBarMod : Mod, ITogglableMod, IGlobalSettings<Settings>
    {
        private Display display;
        internal static Settings Options = new Settings();
        public PaleBarMod() : base("PaleBar") { }
        public override string GetVersion() => "1.0.0";
        public void OnLoadGlobal(Settings data) { Options = data ?? new Settings(); }
        public Settings OnSaveGlobal() => Options;

        public override void Initialize()
        {
            if (display) return;
            var root = new GameObject("PaleBar HUD");
            Obj.DontDestroyOnLoad(root);
            display = root.AddComponent<Display>();
            Log("PaleBar 1.0.0 ready. F8 show/hide, F9 position, F10 size.");
        }

        public void Unload()
        {
            if (!display) return;
            display.enabled = false;
            Obj.Destroy(display.gameObject);
            display = null;
        }
    }

    internal sealed class Display : MonoBehaviour
    {
        private sealed class Tracked
        {
            public HealthManager Actor;
            public PlayMakerFSM State, Ending;
            public int Role;
        }

        private readonly List<Tracked> units = new List<Tracked>(8);
        private int room, loadedScene = -1;
        private bool initialScan;
        private Encounter battle;
        private Artwork art;
        private Reading view;
        private float opacity, hold;
        private static readonly float[] Sizes = { 1f, 1.25f, .8f };
        private string sceneName;

        private void Awake()
        {
            useGUILayout = false;
            art = new Artwork();
        }
        private void OnEnable()
        {
            ModHooks.OnEnableEnemyHook += EnemyEnabled;
            Scenes.activeSceneChanged += Changed;
            Enter(Scenes.GetActiveScene());
        }
        private void OnDisable()
        {
            ModHooks.OnEnableEnemyHook -= EnemyEnabled;
            Scenes.activeSceneChanged -= Changed;
            units.Clear();
        }
        private void OnDestroy() { art?.Dispose(); }
        private void Changed(Scene oldScene, Scene next) => Enter(next);

        private void Enter(Scene scene)
        {
            units.Clear();
            loadedScene = scene.handle;
            sceneName = scene.name ?? "";
            room = Rooms.Identify(sceneName);
            battle = room == 0 ? null : new Encounter(room);
            initialScan = room != 0;
            opacity = 0;
            hold = 0;
            view = default;
        }

        private bool EnemyEnabled(GameObject enemy, bool alreadyDead)
        {
            // This is a notification only. Always preserve the upstream result.
            if (room != 0 && !alreadyDead && enemy && enemy.scene.handle == loadedScene)
            {
                // The hook supplies the object, not the individual component.
                // A second component can appear when the next phase wakes up.
                if ((room == 13 || room == 15 || room == 36) && Rooms.Role(room, enemy.name) >= 10)
                    foreach (var hp in enemy.GetComponents<HealthManager>()) Track(hp);
                else
                    Track(enemy.GetComponent<HealthManager>());
            }
            return alreadyDead;
        }
        private void Track(HealthManager h)
        {
            if (!h || h.gameObject.scene.handle != loadedScene) return;
            int role = Rooms.Role(room, h.name);
            if (role == 0) return;
            if (role == 2 && (room == 3 || room == 39) &&
                (!h.transform.parent || Rooms.Role(room, h.transform.parent.name) != 1)) return;
            for (int j = 0; j < units.Count; j++)
                if (units[j].Actor == h) return;
            var node = new Tracked { Actor = h, Role = role };
            if (room == 3 || room == 39 || room == 10 || room == 13 || room == 36 || room == 42)
            {
                foreach (var fsm in h.GetComponents<PlayMakerFSM>())
                {
                    switch (fsm.FsmName)
                    {
                        case "FalseyControl": case "nailmaster": case "Mage Lord 2": node.State = fsm; break;
                        case "Control": if (room == 42) node.State = fsm; break;
                        case "Attack Commands": if (room == 42) node.Ending = fsm; break;
                    }
                }
            }
            units.Add(node);
        }

        private void LateUpdate()
        {
            var opt = PaleBarMod.Options;
            if (Input.GetKeyDown(KeyCode.F8)) opt.Visible = !opt.Visible;
            if (Input.GetKeyDown(KeyCode.F9)) opt.AtTop = !opt.AtTop;
            if (Input.GetKeyDown(KeyCode.F10)) opt.Size = (Mathf.Clamp(opt.Size,0,2) + 1) % 3;
            if (battle == null) return;
            if (initialScan)
            {
                initialScan = false;
                // Once per arena, to catch objects activated before the API
                // announced the new scene. Late spawns arrive through the hook.
#pragma warning disable 618
                foreach (var h in Obj.FindObjectsOfType<HealthManager>()) Track(h);
#pragma warning restore 618
            }
            Frame frame = default;
            var controller = BossSceneController.Instance;
            var capacities = controller ? controller.BossHealthLookup : null;
            for (int i = units.Count - 1; i >= 0; --i)
            {
                var node = units[i];
                var h = node.Actor;
                if (!h) { units.RemoveAt(i); continue; }
                if (!h.gameObject.activeInHierarchy) continue;
                // Only a subset of the bosses are registered in BossHealthLookup.
                // Use their difficulty-adjusted health when available. Later phase
                // changes and unregistered actors are observed directly.
                int reported = 0;
                if (node.Role == 1 && capacities != null && capacities.TryGetValue(h, out var info))
                    reported = info.adjustedHP;
                frame.Add(node.Role, h.isDead ? 0 : Math.Max(h.hp, 0), node.State ? node.State.ActiveStateName : null,
                    node.Ending && node.Ending.ActiveStateName == "Final Hit", reported);
            }
            view = battle.Read(frame);
            if (view.Max == 0) return;
            if (view.Finished) hold += Time.deltaTime;
            bool clear = view.Finished && hold > (room == 42 ? 1.45f : .55f);
            opacity = Mathf.MoveTowards(opacity, clear ? 0f : 1f, Time.deltaTime * (clear ? 3f : 6f));
        }

        private void OnGUI()
        {
            if (opacity <= 0 || view.Max <= 0 || Event.current.type != EventType.Repaint || art == null) return;
            var opt = PaleBarMod.Options;
            // Hit stop can also take timeScale to zero. Only hide in the actual pause menu.
            if (!opt.Visible || (GameManager.instance && GameManager.instance.isPaused)) return;
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f) * Sizes[Mathf.Clamp(opt.Size,0,2)];
            if (scale <= 0) return;
            Color color = GUI.color;
            int depth = GUI.depth;
            var matrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.color = new Color(1f,1f,1f,opacity);
                GUI.depth = -2000;
                art.Paint(room, sceneName, view, scale, opt.AtTop);
            }
            finally { GUI.color = color; GUI.depth = depth; GUI.matrix = matrix; }
        }
    }
}
