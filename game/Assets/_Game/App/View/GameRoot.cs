using System;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GD.App.View
{
    /// <summary>Composition root, the only object in Boot.unity: loads the data, makes the Sim with the features of
    /// App/Sim/FeatureList.cs, the clock that steps it, the camera, the sun, the views and the pointer input, then starts
    /// the View features (FeatureList.cs). The player's ship is a Sim entity; its model is the ship's own .glb with every
    /// empty node "part:name#n" filled by a copy of "part:name" from parts.glb, and a thruster on each engine_ anchor.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public const ulong Seed = 1; // one fixed world seed for every player (decision 2026-12-10); the TestBridge restarts the same game from it to record a replay

        [SerializeField] GameObject ship;
        [SerializeField] GameObject parts;

        public GameObject Ship => ship;
        public GameObject Parts => parts;
        public TickDriver Driver { get; private set; }
        public BodyViews Bodies { get; private set; }

        void Start()
        {
            Application.runInBackground = true;   // also set in the project (ProjectSetup.Background): a lost focus pauses nothing, in menus too
            Show();
            Debug.Log($"game_ready ship={ship.name} version={BuildInfo.Version} commit={BuildInfo.Commit}");
        }

        /// <summary>Builds the game; returns the camera (Editor/Snapshot.cs draws with it).</summary>
        public Camera Show()
        {
            var data = GameData.Load();
            var rules = GameSave.Rules(data);
            var basis = carried ?? (DeviceSave.Enabled ? ReadDeviceSave(rules) : null); // the Editor starts a new game: its PlayerPrefs would leak from one test run into the next
            carried = null;
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Simulation sim;
            int player;
            try { sim = NewGame.Create(Seed, data, out player, basis, now); }
            catch (Exception) when (basis != null) // a save that reads but does not start (data changed under it): keep it, start new
            {
                Debug.LogWarning("device save does not fit this version: kept as a backup, starting a new game");
                DeviceSave.KeepBackup(DeviceSave.Text);
                basis = null;
                sim = NewGame.Create(Seed, data, out player, null, now);
            }
            DeviceSave.Started();
            Driver = gameObject.AddComponent<TickDriver>();
            Driver.Run(sim);
            var camera = GameCamera.Create();
            camera.UseTuning(CameraTuning.Of(data));
            this.camera = camera;
            lengths.Clear();
            foreach (var c in data.Get(Ships.Topic())) lengths[c.Id] = c.Length;
            var look = LightTuning.Of(data);
            WorldLook.Apply(look);   // the key light without shadows, the ambient, the reflections (data/light.json)
            WorldLook.Grade(camera.Camera, look);
            Nebula.Create(camera.transform, look.Nebula);
            var heights = HeightTuning.Of(data);
            foreach (var layer in data.Get(SpaceLayer.Topic()))
                if (layer.IsDust) Dust.Create(camera, layer, camera.ZoomMax, -heights.Dust); // the grit and the scrap that show the flight (data/layers.json), standing still below the plane
            Bodies = BodyViews.Create(Driver);
            context = null; painted = 0;   // a game made again (the TestBridge, the editor's pictures) paints its new model afresh
            shipModels = Resources.Load<ModelSet>(ShipModels);
            this.player = player; playerHeight = heights.Player;
            Draw();
            var pointer = gameObject.AddComponent<PointerInput>();
            pointer.Init(Driver, camera, player, heights);
            if (DeviceSave.Enabled) DeviceSaver.Attach(gameObject, Driver, rules, player, basis); // before the features: their Views may copy the save
            ClockTeller.Attach(gameObject, Driver, player);
            DebugTrip.Offer(Driver, data, rules, player, basis);   // the Debug menu's jump to any system
            JumpTrip.Attach(gameObject, Driver, data, rules, player, basis);   // a finished jump: the next system from the save
            context = new ViewContext(Driver, camera, Bodies, data, player, pointer);
            FeatureList.Start(context);
            RespawnTrip.Attach(context, data, rules, player, basis);   // a lost ship whose last station is in another system: the game goes on there
            Paint(Driver.Sim);   // a saved paint shows from the first frame
            return camera.Camera;
        }

        /// <summary>The save the next game starts from when it is not the device's (a jump in the Editor, where the device save is off); used once.</summary>
        static SaveData carried;

        /// <summary>Builds the game again from <paramref name="save"/> (a jump to the next system): it becomes the device save and Boot is loaded afresh, as a restored copy is; in the Editor, where the device save is off, the save is handed over in memory.</summary>
        public static void Restart(SaveData save, SaveRules rules)
        {
            carried = save;
            string text = null;
            try { text = Save.Write(save, rules); }
            catch (Exception) { Debug.LogWarning("jump: the save of the next system could not be written; the game goes on from memory"); }   // never the save's text in a log
            if (DeviceSave.Enabled && text != null) DeviceSave.Replace(text, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public const string ShipModels = ModelSet.Ships;
        ModelSet shipModels;
        int player;
        float playerHeight;
        string drawnClass;
        ViewContext context;
        ulong painted;   // the key of the paint on the player's model now (0: as built)
        GameCamera camera;
        readonly System.Collections.Generic.Dictionary<string, float> lengths = new System.Collections.Generic.Dictionary<string, float>();

        void LateUpdate() => Draw();   // before BodyViews places the bodies (its order is 100)

        /// <summary>The player's ship is drawn as the class it flies: when the class changes (a ship boarded in the garage, the free ship after a loss) its model is made again.
        /// The editor's pictures call it (they run no LateUpdate).</summary>
        public void Draw()
        {
            var sim = Driver ? Driver.Sim : null;
            if (sim == null || !sim.World.Ships.Has(player)) return;
            var cls = sim.World.Ships.Get(player).Class;
            if (cls == drawnClass && Bodies.Of(player)) { Paint(sim); return; }
            drawnClass = cls;
            if (camera && lengths.TryGetValue(cls, out var length)) camera.FitShip(length, playerHeight);   // the closest zoom follows the ship that is flown
            var model = shipModels ? shipModels.Find(cls) : null;
            if (!model) { if (shipModels) Debug.LogError($"GameRoot: no model for ship class \"{cls}\" in Resources/{ShipModels}: run ProjectSetup"); model = ship; }
            var old = Bodies.Of(player);
            if (old) Scrap.Kill(old.gameObject);
            var body = Instantiate(model);
            body.name = model.name;
            ModelParts.Fill(body, parts);
            ModelParts.Mount(body, parts, "engine_", "part:thruster"); // a thruster on each engine slot; the fitting feature's View shows only those with a module (all, when it is not in the game)
            Exhaust.Fit(body); // the fire behind each thruster; the Flight feature's View sets how hard the engines work (none without it: no fire)
            ModelParts.Show(body, Side.Outside, detail: true); // the player's own ship has the detail layer; no deck is drawn
            Bodies.Add(player, body, playerHeight);
            painted = 0;
            Paint(sim);
        }

        /// <summary>Puts the paint the Sim says the ship flown wears on its model (a feature owns paints: without one the model stays as built); a paint already on it is not put on again.</summary>
        void Paint(Simulation sim)
        {
            var model = Bodies.Of(player);
            if (context == null || !model || !sim.World.Ships.Has(player)) return;
            var paint = context.Paint.Of(sim, player, sim.World.Ships.Get(player).Class);
            var key = paint?.Key ?? 0;
            if (key == painted) return;
            painted = key;
            ShipPaint.Apply(model.gameObject, paint);
        }


        /// <summary>The save on the device as a SaveData, or null (none, or unreadable: then the text is kept as a backup and a warning says so, without any of its content).</summary>
        static SaveData ReadDeviceSave(SaveRules rules)
        {
            var text = DeviceSave.Text;
            if (text == null) return null;
            try
            {
                var save = Save.Read(text, rules);
                if (save.Notes.Count > 0) Debug.LogWarning($"device save: {save.Notes.Count} notes, {save.KeptShips.Count} ships and {save.KeptSetups.Count} fittings of unknown classes kept aside"); // counts only: no text of the save
                return save;
            }
            catch (FormatException)
            {
                Debug.LogWarning($"device save unreadable ({text.Length} characters): kept as a backup, starting a new game");
                DeviceSave.KeepBackup(text);
                return null;
            }
        }
    }
}
