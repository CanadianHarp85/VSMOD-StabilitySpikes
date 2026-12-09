using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace StabilitySpikes
{
    /// <summary>Server side: held-beacon stability effects and rift breaking.</summary>
    public class HeldBeaconsAndRifts
    {
        readonly ICoreServerAPI sapi;
        readonly StabilitySpikesMod mod;
        readonly Dictionary<string, double> lastStability = new Dictionary<string, double>();

        // Rifts (by id) currently in range of a placed beacon, with when that started (ms).
        readonly Dictionary<int, long> riftTimers = new Dictionary<int, long>();
        ModSystem riftSys;
        FieldInfo riftsByIdField;
        FieldInfo riftPosField, riftDieField, riftIdField, riftSizeField;
        bool riftReflectionFailed;

        public HeldBeaconsAndRifts(ICoreServerAPI sapi, StabilitySpikesMod mod)
        {
            this.sapi = sapi;
            this.mod = mod;
            sapi.Event.RegisterGameTickListener(OnTick250ms, 250);
            sapi.Event.RegisterGameTickListener(OnTick1s, 1000);
        }

        static bool IsBeacon(ItemSlot slot) => Is(slot, "stablebeacon", "stabilitylantern");
        static bool IsUnstableBeacon(ItemSlot slot) => Is(slot, "unstablebeacon", "instabilitylantern");

        static bool Is(ItemSlot slot, string a, string b)
        {
            var c = slot?.Itemstack?.Collectible;
            return c != null && c.Code.Domain == "stabilityspikes" && (c.Code.Path == a || c.Code.Path == b);
        }

        void OnTick250ms(float dt)
        {
            var cfg = mod.Config;
            if (!sapi.World.Config.GetBool("temporalStability", true)) return;

            foreach (IServerPlayer plr in sapi.World.AllOnlinePlayers)
            {
                var ent = plr.Entity;
                if (ent == null || plr.ConnectionState != EnumClientState.Playing || plr.InventoryManager == null) continue;

                double cur = ent.WatchedAttributes.GetDouble("temporalStability", 1);
                var rslot = plr.InventoryManager.ActiveHotbarSlot;
                var lslot = ent.LeftHandItemSlot;
                bool right = IsBeacon(rslot), left = IsBeacon(lslot);
                bool uright = IsUnstableBeacon(rslot), uleft = IsUnstableBeacon(lslot);
                bool stableHeld = right || left, unstableHeld = uright || uleft;
                double updated = cur;

                if (stableHeld != unstableHeld && lastStability.TryGetValue(plr.PlayerUID, out double prev) && cur < prev)
                {
                    double lost = prev - cur;
                    // Stable beacon: give back part of what was lost. Unstable beacon: lose that much again.
                    updated = stableHeld
                        ? Math.Min(prev, cur + lost * GameMath.Clamp(cfg.HeldBeaconLossReduction, 0, 1))
                        : Math.Max(0, cur - lost * Math.Max(0, cfg.HeldUnstableBeaconLossIncrease));
                }
                if (right && left && updated < cfg.BothHandsMinStability) updated = cfg.BothHandsMinStability;
                if (uright && uleft && updated > cfg.BothHandsUnstableMaxStability) updated = cfg.BothHandsUnstableMaxStability;
                if (updated != cur) ent.WatchedAttributes.SetDouble("temporalStability", updated);
                lastStability[plr.PlayerUID] = updated;
            }
        }

        bool ResolveRifts()
        {
            if (riftsByIdField != null) return true;
            if (riftReflectionFailed) return false;
            riftSys = sapi.ModLoader.GetModSystem("Vintagestory.GameContent.ModSystemRifts");
            riftsByIdField = riftSys?.GetType().GetField("riftsById", BindingFlags.Instance | BindingFlags.Public);
            Type riftType = riftsByIdField?.FieldType.GetGenericArguments().Length == 2 ? riftsByIdField.FieldType.GetGenericArguments()[1] : null;
            riftPosField = riftType?.GetField("Position");
            riftDieField = riftType?.GetField("DieAtTotalHours");
            riftIdField = riftType?.GetField("RiftId");
            riftSizeField = riftType?.GetField("Size");
            if (riftsByIdField == null || riftPosField == null || riftDieField == null || riftIdField == null)
            {
                riftReflectionFailed = true;
                riftsByIdField = null;
                sapi.Logger.Warning("[stabilityspikes] Could not find the rift system, rift breaking is off.");
                return false;
            }
            return true;
        }

        void OnTick1s(float dt)
        {
            var cfg = mod.Config;
            if (cfg.RiftBreakRadius <= 0) return;
            var beacons = mod.BeaconCenters.Concat(mod.HeldStable).ToArray();
            if (beacons.Length == 0) { riftTimers.Clear(); return; }
            if (!ResolveRifts()) return;

            var dict = riftsByIdField.GetValue(riftSys) as IDictionary;
            if (dict == null) return;

            long now = sapi.World.ElapsedMilliseconds;
            double totalHours = sapi.World.Calendar.TotalHours;
            double r2 = cfg.RiftBreakRadius * cfg.RiftBreakRadius;
            var seen = new HashSet<int>();

            foreach (var rift in dict.Values)
            {
                var pos = riftPosField.GetValue(rift) as Vec3d;
                if (pos == null) continue;
                int id = (int)riftIdField.GetValue(rift);

                bool near = false;
                for (int i = 0; i < beacons.Length && !near; i++)
                {
                    near = beacons[i].SquareDistanceTo(pos) <= r2;
                }
                if (!near) continue;

                seen.Add(id);
                if (!riftTimers.TryGetValue(id, out long since)) { riftTimers[id] = now; continue; }
                if (now - since < cfg.RiftBreakSeconds * 1000) continue;

                // Fade it out over a few seconds; the rift system removes it and tells clients.
                double die = (double)riftDieField.GetValue(rift);
                riftDieField.SetValue(rift, Math.Min(die, totalHours + 0.05));
            }

            var stale = new List<int>();
            foreach (var id in riftTimers.Keys) if (!seen.Contains(id)) stale.Add(id);
            foreach (var id in stale) riftTimers.Remove(id);
        }

        /// <summary>Move a newly spawned rift next to the nearest unstable beacon in range (if any).</summary>
        public void AttractRift(object rift)
        {
            try
            {
                var cfg = mod.Config;
                var centers = mod.UnstableCenters.Concat(mod.HeldUnstable).ToArray();
                if (rift == null || centers.Length == 0 || cfg.RiftAttractRange <= 0 || !ResolveRifts()) return;
                var pos = riftPosField.GetValue(rift) as Vec3d;
                if (pos == null) return;

                int dimension = new BlockPos(0).SetAndCorrectDimension(pos).dimension;
                Vec3d best = null;
                double bestD = cfg.RiftAttractRange * cfg.RiftAttractRange;
                foreach (var c in centers)
                {
                    if (new BlockPos(0).SetAndCorrectDimension(c).dimension != dimension) continue;
                    double d = c.HorizontalSquareDistanceTo(pos.X, pos.Z);
                    if (d <= bestD) { bestD = d; best = c; }
                }
                if (best == null) return;

                var rand = sapi.World.Rand;
                double angle = rand.NextDouble() * GameMath.TWOPI;
                double dist = 3 + rand.NextDouble() * 4;
                var bp = new BlockPos((int)Math.Floor(best.X + Math.Cos(angle) * dist), 0, (int)Math.Floor(best.Z + Math.Sin(angle) * dist), dimension);
                bp.Y = sapi.World.BlockAccessor.GetTerrainMapheightAt(bp);
                float size = riftSizeField != null ? (float)riftSizeField.GetValue(rift) : 3f;
                riftPosField.SetValue(rift, new Vec3d(bp.X + 0.5, bp.InternalY + size / 2f + 1, bp.Z + 0.5));
            }
            catch (Exception e)
            {
                sapi.Logger.Warning("[stabilityspikes] Could not move rift: {0}", e.Message);
            }
        }
    }
}
