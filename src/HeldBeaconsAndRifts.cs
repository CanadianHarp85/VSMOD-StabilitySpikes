using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
        FieldInfo riftPosField, riftDieField, riftIdField;
        bool riftReflectionFailed;

        public HeldBeaconsAndRifts(ICoreServerAPI sapi, StabilitySpikesMod mod)
        {
            this.sapi = sapi;
            this.mod = mod;
            sapi.Event.RegisterGameTickListener(OnTick250ms, 250);
            sapi.Event.RegisterGameTickListener(OnTick1s, 1000);
        }

        static bool IsBeacon(ItemSlot slot)
        {
            var c = slot?.Itemstack?.Collectible;
            return c != null && c.Code.Domain == "stabilityspikes" && (c.Code.Path == "stablebeacon" || c.Code.Path == "stabilitylantern");
        }

        void OnTick250ms(float dt)
        {
            var cfg = mod.Config;
            if (!sapi.World.Config.GetBool("temporalStability", true)) return;

            foreach (IServerPlayer plr in sapi.World.AllOnlinePlayers)
            {
                var ent = plr.Entity;
                if (ent == null || plr.ConnectionState != EnumClientState.Playing) continue;

                double cur = ent.WatchedAttributes.GetDouble("temporalStability", 1);
                bool right = IsBeacon(plr.InventoryManager.ActiveHotbarSlot);
                bool left = IsBeacon(ent.LeftHandItemSlot);
                double updated = cur;

                if ((right || left) && lastStability.TryGetValue(plr.PlayerUID, out double prev) && cur < prev)
                {
                    // Give back part of whatever was lost since the last check.
                    updated = Math.Min(prev, cur + (prev - cur) * GameMath.Clamp(cfg.HeldBeaconLossReduction, 0, 1));
                }
                if (right && left && updated < cfg.BothHandsMinStability)
                {
                    updated = cfg.BothHandsMinStability;
                }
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
            var beacons = mod.BeaconCenters;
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
    }
}
