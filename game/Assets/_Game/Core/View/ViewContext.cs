using GD.Data;

namespace GD.Core.View
{
    /// <summary>What a feature's View gets when the game starts (App/View/FeatureList.cs): the Sim's clock, the camera,
    /// the body views, the data and the player's ship.
    /// <para>Rule: the Sim can be replaced while the game runs (the TestBridge restarts it, scenarios swap it), so a view reads
    /// <c>Driver.Sim</c> afresh every frame, never keeps a <c>Simulation</c> or <c>World</c> in a field, and does not change the Sim in Start.</para></summary>
    public sealed class ViewContext
    {
        public TickDriver Driver { get; }
        public GameCamera Camera { get; }
        public BodyViews Bodies { get; }
        public DataSet Data { get; }
        public int Player { get; }
        /// <summary>The pointer: a View that wants presses first adds an <see cref="IPointerClaim"/> (null in a scene with no pointer).</summary>
        public PointerInput Pointer { get; }
        /// <summary>Where features put what the in-flight GUI shows (never null).</summary>
        public HudSlots Hud { get; }
        /// <summary>What sits on the ships' slots, as the feature that knows says (never null).</summary>
        public ShipGear Gear { get; } = new ShipGear();
        /// <summary>Which paint a ship wears, as the feature that owns paints says (the Reader is null without it: every ship in the colours it was built in).</summary>
        public ShipPaint Paint { get; } = new ShipPaint();
        /// <summary>The show of the player's ship being lost: the features that have a part in it listen here (<see cref="ShipLoss"/>).</summary>
        public ShipLoss Loss { get; }
        /// <summary>Where a feature that blows something up says so; whoever draws the explosions of the fights draws it.</summary>
        public Blasts Blasts { get; } = new Blasts();
        /// <summary>What shows in the darkness of a dark system: ripples of what nobody sees, lights that shine through.</summary>
        public DarkMarks Dark { get; } = new DarkMarks();
        /// <summary>True while the ship races between two systems, up to where it begins to slow down (the feature that flies it there says so): the sound of the flight swells and holds with it.</summary>
        public bool Rushing { get; set; }
        PickupNotes notes;
        /// <summary>What the player just picked up, written by the ship: the features that pick things up add their lines here (made when first asked for).</summary>
        public PickupNotes Notes => notes ? notes : notes = PickupNotes.Create(this);
        /// <summary>True while a spoken message card (Earth Control's) is on screen: popups that would cover it wait.</summary>
        public bool Speaking { get; set; }
        /// <summary>The menu screen that covers the flight now (null: none), and how a feature opens one by its id; the HUD puts them here.</summary>
        public System.Func<string> ScreenNow { get; set; }
        public System.Action<string> OpenScreen { get; set; }

        public ViewContext(TickDriver driver, GameCamera camera, BodyViews bodies, DataSet data, int player, PointerInput pointer = null, HudSlots hud = null)
        {
            Driver = driver; Camera = camera; Bodies = bodies; Data = data; Player = player; Pointer = pointer; Hud = hud ?? new HudSlots();
            Loss = new ShipLoss(driver, bodies, player);
            if (pointer) Loss.Happened += _ => pointer.LetGo();
        }
    }
}
