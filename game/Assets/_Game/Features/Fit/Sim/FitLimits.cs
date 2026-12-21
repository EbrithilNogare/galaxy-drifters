using System;
using GD.Core.Sim;

namespace GD.Features.Fit.Sim
{
    /// <summary>The most a ship class can reach in each number (the full bar of the Fit screen's stats: 100 % = this hull at its best for that number): every slot that can give the number holds the module
    /// and mark that give the most of it per cell (among the marks whose size fits the grid, so the 1-wide Nano stops at M2). Each number on its own: the most shield fills every inner cell with shields,
    /// the most cargo every inner cell with cargo. HP is the class's hull; power is the supply with every inner cell a generator.</summary>
    public static class FitLimits
    {
        public static FitReport Most(FitRules rules, string ship)
        {
            var s = rules.Ship(ship);
            if (s == null) return default;
            var shape = s.Shape;
            float Best(string key)
            {
                var most = 0f;
                foreach (var kind in rules.Modules)
                {
                    var cells = kind.Kind == SlotKind.Inner ? shape.Inner : kind.Kind == SlotKind.Engine ? shape.Engines : shape.Outer;
                    if (cells == 0 || kind.Of(key) <= 0f) continue;
                    foreach (var mark in rules.Marks)
                    {
                        var (w, h) = mark.SizeFor(kind);
                        if (kind.Kind == SlotKind.Inner && !(w <= shape.W && h <= shape.H || h <= shape.W && w <= shape.H)) continue;
                        var perCell = kind.Of(key) * mark.FactorFor(kind) / (kind.Grows ? w * h : 1);
                        most = Math.Max(most, perCell * cells);
                    }
                }
                return most;
            }
            var t = rules.Tuning;
            return new FitReport
            {
                Stats = new ShipStats { Speed = ShipSpeeds.Of(Best("thrust"), s.Mass), Cargo = s.Cargo + Best("cargo"), Shield = Best("shield"), Regen = Best("regen"), Dps = Best("dps"), RepairBoost = 1 + Best("repair") / 100f },
                Supply = t.PowerBase + t.PowerPerSlot * (shape.Engines + shape.Outer) + Best("power"),
                Energy = t.Energy + Best("energy"),
                Cells = shape.Inner,
            };
        }
    }
}
