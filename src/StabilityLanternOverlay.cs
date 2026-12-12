using System;
using System.Collections.Generic;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace StabilitySpikes
{
    /// <summary>
    /// Client-side overlay for the Stability Lantern: tints the ground around a held or nearby placed
    /// lantern green where it is stable and red where it is not, with unstable edges marked brighter.
    /// </summary>
    public class StabilityLanternOverlay
    {
        const int HighlightSlot = 7712;
        const string LanternCode = "stabilitylantern";

        readonly ICoreClientAPI capi;
        readonly StabilitySpikesMod mod;
        System.Func<double, double, double, float> getStability;

        readonly object lanternLock = new object();
        readonly HashSet<BlockPos> placedLanterns = new HashSet<BlockPos>();

        bool showing;
        BlockPos lastCenter;
        double lastBuildTotalMs;

        public StabilityLanternOverlay(ICoreClientAPI capi, StabilitySpikesMod mod)
        {
            this.capi = capi;
            this.mod = mod;
            capi.Event.RegisterGameTickListener(OnTick, 500);
        }

        public void AddLantern(BlockPos pos) { lock (lanternLock) placedLanterns.Add(pos.Copy()); }
        public void RemoveLantern(BlockPos pos) { lock (lanternLock) placedLanterns.Remove(pos); }

        bool ResolveStabilityFunc()
        {
            if (getStability != null) return true;
            ModSystem sys = capi.ModLoader.GetModSystem("Vintagestory.GameContent.SystemTemporalStability");
            MethodInfo mi = sys?.GetType().GetMethod("GetTemporalStability", new[] { typeof(double), typeof(double), typeof(double) });
            if (mi == null) return false;
            getStability = (System.Func<double, double, double, float>)Delegate.CreateDelegate(typeof(System.Func<double, double, double, float>), sys, mi);
            return true;
        }

        static bool IsLantern(ItemSlot slot)
        {
            var coll = slot?.Itemstack?.Collectible;
            return coll != null && coll.Code.Domain == "stabilityspikes" && (coll.Code.Path == LanternCode || coll.Code.Path == "instabilitylantern");
        }

        BlockPos FindCenter()
        {
            var plr = capi.World.Player;
            var ent = plr?.Entity;
            if (ent == null) return null;

            if (IsLantern(plr.InventoryManager.ActiveHotbarSlot) || IsLantern(ent.LeftHandItemSlot))
            {
                return ent.Pos.AsBlockPos;
            }

            BlockPos best = null;
            double bestDist = mod.Config.PlacedLanternViewRange * mod.Config.PlacedLanternViewRange;
            lock (lanternLock)
            {
                foreach (var p in placedLanterns)
                {
                    if (p.dimension != ent.Pos.Dimension) continue;
                    double d = p.DistanceSqTo(ent.Pos.X, ent.Pos.InternalY, ent.Pos.Z);
                    if (d <= bestDist) { bestDist = d; best = p; }
                }
            }
            return best?.Copy();
        }

        void OnTick(float dt)
        {
            var center = FindCenter();
            if (center == null || !ResolveStabilityFunc())
            {
                if (showing) Clear();
                return;
            }

            // Rebuild when the centre moves, or every few seconds (storms change stability over time).
            double now = capi.ElapsedMilliseconds;
            if (showing && lastCenter != null && lastCenter.Equals(center) && now - lastBuildTotalMs < 3000) return;

            Build(center);
            lastCenter = center;
            lastBuildTotalMs = now;
            showing = true;
        }

        void Clear()
        {
            capi.World.HighlightBlocks(capi.World.Player, HighlightSlot, new List<BlockPos>(), new List<int>());
            showing = false;
            lastCenter = null;
        }

        void Build(BlockPos center)
        {
            var cfg = mod.Config;
            int r = Math.Max(1, cfg.LanternOverlayRadius);
            int size = r * 2 + 1;
            var ba = capi.World.BlockAccessor;

            // For each column: the floor block and whether the space above it is stable.
            var floor = new BlockPos[size, size];
            var stable = new bool[size, size];
            var tmp = new BlockPos(center.dimension);

            for (int dx = -r; dx <= r; dx++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    if (dx * dx + dz * dz > r * r) continue;
                    int x = center.X + dx, z = center.Z + dz;
                    for (int y = center.Y + 4; y >= center.Y - 8; y--)
                    {
                        tmp.Set(x, y, z);
                        Block b = ba.GetBlock(tmp);
                        if (b == null || b.Id == 0 || b.CollisionBoxes == null || b.CollisionBoxes.Length == 0) continue;
                        tmp.Set(x, y + 1, z);
                        Block above = ba.GetBlock(tmp);
                        if (above != null && above.Id != 0 && above.CollisionBoxes != null && above.CollisionBoxes.Length > 0) continue;

                        floor[dx + r, dz + r] = new BlockPos(x, y, z, center.dimension);
                        stable[dx + r, dz + r] = getStability(x + 0.5, floor[dx + r, dz + r].InternalY + 1.5, z + 0.5) >= 1f;
                        break;
                    }
                }
            }

            int green = ColorUtil.ColorFromRgba(40, 210, 120, cfg.OverlayStableAlpha);
            int red = ColorUtil.ColorFromRgba(220, 40, 40, cfg.OverlayUnstableAlpha);
            int edge = ColorUtil.ColorFromRgba(255, 70, 30, cfg.OverlayEdgeAlpha);

            var positions = new List<BlockPos>();
            var colors = new List<int>();
            for (int i = 0; i < size; i++)
            {
                for (int k = 0; k < size; k++)
                {
                    var pos = floor[i, k];
                    if (pos == null) continue;
                    positions.Add(pos);
                    if (stable[i, k]) { colors.Add(green); continue; }

                    bool isEdge =
                        (i > 0 && floor[i - 1, k] != null && stable[i - 1, k]) ||
                        (i < size - 1 && floor[i + 1, k] != null && stable[i + 1, k]) ||
                        (k > 0 && floor[i, k - 1] != null && stable[i, k - 1]) ||
                        (k < size - 1 && floor[i, k + 1] != null && stable[i, k + 1]);
                    colors.Add(isEdge ? edge : red);
                }
            }

            capi.World.HighlightBlocks(capi.World.Player, HighlightSlot, positions, colors, EnumHighlightBlocksMode.Absolute, EnumHighlightShape.Arbitrary);
        }
    }
}
