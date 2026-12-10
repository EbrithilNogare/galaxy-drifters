using GD.Data;

namespace GD.Core.View
{
    /// <summary>What a feature's View gets when the game starts (App/View/FeatureList.cs): the Sim's clock, the camera,
    /// the body views, the data and the player's ship.</summary>
    public sealed class ViewContext
    {
        public TickDriver Driver { get; }
        public GameCamera Camera { get; }
        public BodyViews Bodies { get; }
        public DataSet Data { get; }
        public int Player { get; }

        public ViewContext(TickDriver driver, GameCamera camera, BodyViews bodies, DataSet data, int player)
        {
            Driver = driver; Camera = camera; Bodies = bodies; Data = data; Player = player;
        }
    }
}
