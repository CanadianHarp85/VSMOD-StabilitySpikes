using System;
using System.Collections.Generic;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Datastructures;

namespace StabilitySpikes
{
    public enum SpikeTier { Beacon = 0, Spike = 1, Empowered = 2 }

    public class StabilitySpikesMod : ModSystem
    {
        public const string ConfigFile = "stabilityspikes.json";
        const int ChunkSize = 32;

        public SpikeConfig Config { get; private set; } = new SpikeConfig();

        ICoreAPI api;
        ICoreServerAPI sapi;
        public StabilityLanternOverlay LanternOverlay { get; private set; }
        HeldBeaconsAndRifts riftHelper;
        SpikeSpearCombat spearCombat;
        volatile Vec3d[] heldStable = Array.Empty<Vec3d>();
        volatile Vec3d[] heldUnstable = Array.Empty<Vec3d>();
        internal Vec3d[] HeldStable => heldStable;
        internal Vec3d[] HeldUnstable => heldUnstable;

        readonly object regLock = new object();
        readonly Dictionary<BlockPos, (SpikeTier tier, bool unstable)> beacons = new Dictionary<BlockPos, (SpikeTier, bool)>();
        // Immutable snapshots, swapped on change, so the stability hook can read them from any thread.
        Vec3d[] beaconCenters = Array.Empty<Vec3d>();
        Vec3d[] unstableCenters = Array.Empty<Vec3d>();
        /// <summary>Centres of placed stable beacons, spikes and lanterns.</summary>
        public Vec3d[] BeaconCenters => beaconCenters;
        /// <summary>Centres of placed unstable beacons, instability spikes and lanterns.</summary>
        public Vec3d[] UnstableCenters => unstableCenters;
        Dictionary<(int Dimension, long X, long Z), SpikeTier> protectedChunks = new Dictionary<(int Dimension, long X, long Z), SpikeTier>();
        Dictionary<(int Dimension, long X, long Z), SpikeTier> destabilizedChunks = new Dictionary<(int Dimension, long X, long Z), SpikeTier>();

        public override void Start(ICoreAPI api)
        {
            this.api = api;
            api.RegisterBlockClass("StabilitySpikesMounted", typeof(BlockMountedSpike));
            api.RegisterBlockEntityClass("StabilityBeacon", typeof(BlockEntityStabilityBeacon));
            AiTaskRegistry.Register<AiTaskAttackBeacon>(AiTaskAttackBeacon.TaskId);

            try
            {
                Config = api.LoadModConfig<SpikeConfig>(ConfigFile) ?? new SpikeConfig();
                if (api.Side == EnumAppSide.Server) api.StoreModConfig(Config, ConfigFile);
            }
            catch (Exception e)
            {
                api.Logger.Warning("[stabilityspikes] Could not read config, using defaults: {0}", e.Message);
                Config = new SpikeConfig();
            }
        }

        public override void AssetsFinalize(ICoreAPI api)
        {
            HookEvent("Vintagestory.GameContent.SystemTemporalStability", "OnGetTemporalStability", nameof(OnGetTemporalStability));
        }

        public override void StartClientSide(ICoreClientAPI capi)
        {
            LanternOverlay = new StabilityLanternOverlay(capi, this);
            capi.Event.RegisterGameTickListener(_ => UpdateHeldSpearCenters(), 250);
        }

        public override void StartServerSide(ICoreServerAPI sapi)
        {
            this.sapi = sapi;
            spearCombat = new SpikeSpearCombat(sapi);
            sapi.Event.RegisterGameTickListener(_ => UpdateHeldSpearCenters(), 250);
            sapi.Event.RegisterGameTickListener(OnServerTick1s, 1000);
            sapi.Event.OnTrySpawnEntity += OnTrySpawnEntity;
            sapi.Event.OnEntitySpawn += OnEntitySpawn;
            sapi.Event.OnEntitySpawn += AddBeaconHatred;
            sapi.Event.OnEntityLoaded += AddBeaconHatred;
            HookEvent("Vintagestory.GameContent.ModSystemRifts", "OnTrySpawnRift", nameof(OnTrySpawnRift));
            riftHelper = new HeldBeaconsAndRifts(sapi, this);
            HookEvent("Vintagestory.GameContent.ModSystemRifts", "OnRiftSpawned", nameof(OnRiftSpawned));
        }

        void UpdateHeldSpearCenters()
        {
            var stable = new List<Vec3d>();
            var unstable = new List<Vec3d>();
            foreach (var player in api.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer { ConnectionState: not EnumClientState.Playing } ||
                    player.Entity is not { Alive: true, Teleporting: false } entity ||
                    entity.World?.PlayerByUid(entity.PlayerUID)?.InventoryManager == null) continue;
                var right = SpikeSpearCombat.Polarity(player.InventoryManager?.ActiveHotbarSlot);
                var left = SpikeSpearCombat.Polarity(entity.LeftHandItemSlot);
                if (right == SpearPolarity.Stable || left == SpearPolarity.Stable) stable.Add(entity.Pos.XYZ);
                if (right == SpearPolarity.Unstable || left == SpearPolarity.Unstable) unstable.Add(entity.Pos.XYZ);
            }
            heldStable = stable.ToArray();
            heldUnstable = unstable.ToArray();
        }

        public override void Dispose() => spearCombat?.Dispose();

        // --- Registry --------------------------------------------------------

        public void AddBeacon(BlockPos pos, SpikeTier tier, bool unstable)
        {
            lock (regLock) { beacons[pos.Copy()] = (tier, unstable); Rebuild(); }
        }

        public void RemoveBeacon(BlockPos pos)
        {
            lock (regLock) { if (beacons.Remove(pos)) Rebuild(); }
            beaconHits.Remove(pos);
        }

        void Rebuild()
        {
            var centers = new List<Vec3d>();
            var ucenters = new List<Vec3d>();
            var chunks = new Dictionary<(int Dimension, long X, long Z), SpikeTier>();
            var uchunks = new Dictionary<(int Dimension, long X, long Z), SpikeTier>();
            foreach (var kv in beacons)
            {
                var p = kv.Key;
                var (tier, unstable) = kv.Value;
                (unstable ? ucenters : centers).Add(new Vec3d(p.X + 0.5, p.InternalY + 0.5, p.Z + 0.5));
                if (tier == SpikeTier.Beacon) continue;
                var target = unstable ? uchunks : chunks;
                var key = ChunkKey(p.dimension, p.X, p.Z);
                if (!target.TryGetValue(key, out var cur) || tier > cur) target[key] = tier;
            }
            beaconCenters = centers.ToArray();
            unstableCenters = ucenters.ToArray();
            protectedChunks = chunks;
            destabilizedChunks = uchunks;
        }

        static (int Dimension, long X, long Z) ChunkKey(int dimension, double x, double z) =>
            (dimension, (long)Math.Floor(x / ChunkSize), (long)Math.Floor(z / ChunkSize));

        bool IsNearBeacon(double x, double y, double z) => IsNear(beaconCenters, x, y, z);
        bool IsNearUnstableBeacon(double x, double y, double z) => IsNear(unstableCenters, x, y, z);

        bool IsNear(Vec3d[] arr, double x, double y, double z)
        {
            double r2 = Config.BeaconRadius * Config.BeaconRadius;
            for (int i = 0; i < arr.Length; i++)
            {
                double dx = arr[i].X - x, dy = arr[i].Y - y, dz = arr[i].Z - z;
                if (dx * dx + dy * dy + dz * dz <= r2) return true;
            }
            return false;
        }

        /// <summary>Highest spike tier that protects this position, or Beacon if none.</summary>
        SpikeTier ProtectionAt(double x, double y, double z) => IsNear(heldStable, x, y, z) ? SpikeTier.Empowered : TierAt(protectedChunks, x, y, z);
        /// <summary>Highest instability spike tier affecting this position, or Beacon if none.</summary>
        SpikeTier InstabilityAt(double x, double y, double z) => IsNear(heldUnstable, x, y, z) ? SpikeTier.Empowered : TierAt(destabilizedChunks, x, y, z);

        SpikeTier TierAt(Dictionary<(int Dimension, long X, long Z), SpikeTier> chunks, double x, double y, double z)
        {
            if (chunks.Count == 0) return SpikeTier.Beacon;
            int dimension = (int)Math.Floor(y / BlockPos.DimensionBoundary);
            if (!chunks.TryGetValue(ChunkKey(dimension, x, z), out var tier)) return SpikeTier.Beacon;
            y -= (double)dimension * BlockPos.DimensionBoundary;
            if (tier == SpikeTier.Empowered && y > Config.EmpoweredMinY) return SpikeTier.Empowered;
            if (y > Config.SpikeMinY) return SpikeTier.Spike; // an empowered spike also covers everything a plain one does
            return SpikeTier.Beacon;
        }

        // --- Hooks -----------------------------------------------------------

        void HookEvent(string systemName, string eventName, string handlerName)
        {
            try
            {
                ModSystem sys = api.ModLoader.GetModSystem(systemName);
                EventInfo ev = sys?.GetType().GetEvent(eventName);
                MethodInfo handler = typeof(StabilitySpikesMod).GetMethod(handlerName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (ev == null || handler == null)
                {
                    api.Logger.Warning("[stabilityspikes] {0}.{1} not found, that feature is off.", systemName, eventName);
                    return;
                }
                ev.AddEventHandler(sys, Delegate.CreateDelegate(ev.EventHandlerType, this, handler));
            }
            catch (Exception e)
            {
                api.Logger.Warning("[stabilityspikes] Could not hook {0}.{1}: {2}", systemName, eventName, e.Message);
            }
        }

        // Both spikes: no stability loss in their chunk (above their Y limit).
        float OnGetTemporalStability(float stability, double x, double y, double z)
        {
            // A stability spike wins over an instability spike in the same chunk.
            if (ProtectionAt(x, y, z) != SpikeTier.Beacon) return Math.Max(stability, 1f);
            switch (InstabilityAt(x, y, z))
            {
                case SpikeTier.Empowered: return Math.Min(stability, Config.EmpoweredInstabilitySpikeStability);
                case SpikeTier.Spike: return Math.Min(stability, Config.InstabilitySpikeStability);
            }
            return stability;
        }

        // Both spikes: no rifts in their chunk.
        void OnTrySpawnRift(BlockPos pos, ref EnumHandling handling)
        {
            if (ProtectionAt(pos.X, pos.InternalY, pos.Z) != SpikeTier.Beacon) handling = EnumHandling.PreventDefault;
        }

        // --- Creatures that attack beacons ------------------------------------

        readonly Dictionary<BlockPos, int> beaconHits = new Dictionary<BlockPos, int>();

        void AddBeaconHatred(Entity entity)
        {
            try
            {
                if (entity is not EntityAgent agent || entity.Code == null) return;
                if (!WildcardUtil.Match(Config.BeaconHaters, entity.Code.Path)) return;
                var ai = entity.GetBehavior<EntityBehaviorTaskAI>();
                if (ai?.PathTraverser == null || ai.TaskManager.GetTask(AiTaskAttackBeacon.TaskId) != null) return;
                var task = new AiTaskAttackBeacon(agent, new JsonObject(new JObject()), new JsonObject(new JObject()), this);
                ai.TaskManager.AddTask(task);
                task.AfterInitialize();
            }
            catch (Exception e)
            {
                api.Logger.Warning("[stabilityspikes] Could not add beacon-attack AI to {0}: {1}", entity.Code, e.Message);
            }
        }

        /// <summary>True if a placed stable beacon, spike or lantern is at this position.</summary>
        public bool IsHatedBeaconAt(BlockPos pos)
        {
            lock (regLock) return beacons.TryGetValue(pos, out var v) && !v.unstable;
        }

        /// <summary>A creature hit the beacon at pos. Breaks it after enough hits.</summary>
        public void HitBeacon(BlockPos pos)
        {
            SpikeTier tier;
            lock (regLock)
            {
                if (!beacons.TryGetValue(pos, out var v) || v.unstable) return;
                tier = v.tier;
            }
            int needed = tier == SpikeTier.Empowered ? Config.EmpoweredSpikeHitsToBreak : tier == SpikeTier.Spike ? Config.SpikeHitsToBreak : Config.BeaconHitsToBreak;
            beaconHits.TryGetValue(pos, out int hits);
            hits++;

            var ba = sapi.World.BlockAccessor;
            var block = ba.GetBlock(pos);
            sapi.World.PlaySoundAt(new AssetLocation("game:sounds/block/anvil" + (1 + sapi.World.Rand.Next(3))), pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5, null, true, 16, 0.8f);
            sapi.World.SpawnCubeParticles(pos, pos.ToVec3d().Add(0.5, 0.8, 0.5), 0.6f, 8, 0.5f);

            if (hits >= Math.Max(1, needed))
            {
                beaconHits.Remove(pos);
                ba.BreakBlock(pos, null, Config.DropWhenBrokenByCreatures ? 1f : 0f);
            }
            else
            {
                beaconHits[pos.Copy()] = hits;
                ba.DamageBlock(pos, BlockFacing.UP, block.Resistance * hits / needed);
            }
        }

        // Unstable beacons: a newly spawned rift near one is moved next to it.
        void OnRiftSpawned(object rift) => riftHelper?.AttractRift(rift);

        bool IsBlocked(AssetLocation code, double x, double y, double z)
        {
            if (code == null) return false;
            var prot = ProtectionAt(x, y, z);
            if (prot == SpikeTier.Beacon) return false;
            if (prot == SpikeTier.Empowered && WildcardUtil.Match(Config.EmpoweredBlockedEntities, code.Path)) return true;
            return WildcardUtil.Match(Config.SpikeBlockedEntities, code.Path);
        }

        bool OnTrySpawnEntity(IBlockAccessor ba, ref EntityProperties properties, Vec3d pos, long herdId)
        {
            return !IsBlocked(properties?.Code, pos.X, pos.Y, pos.Z);
        }

        // Temporal storms spawn drifters directly, skipping OnTrySpawnEntity. Remove those right away.
        void OnEntitySpawn(Entity entity)
        {
            if (entity is EntityPlayer || entity is EntityItem) return;
            var p = entity.Pos;
            if (!IsBlocked(entity.Code, p.X, p.InternalY, p.Z)) return;
            sapi.Event.EnqueueMainThreadTask(() =>
            {
                if (entity.Alive) entity.Die(EnumDespawnReason.Removed);
            }, "stabilityspikes-despawn");
        }

        // All three blocks: players nearby regain stability.
        void OnServerTick1s(float dt)
        {
            if (!sapi.World.Config.GetBool("temporalStability", true)) return;

            foreach (IServerPlayer plr in sapi.World.AllOnlinePlayers)
            {
                var ent = plr.Entity;
                if (ent == null || plr.ConnectionState != EnumClientState.Playing) continue;
                double change = 0;
                if (IsNearBeacon(ent.Pos.X, ent.Pos.InternalY, ent.Pos.Z) || IsNear(heldStable, ent.Pos.X, ent.Pos.InternalY, ent.Pos.Z)) change += Config.PlayerRecoveryPerSecond * dt;
                if (IsNearUnstableBeacon(ent.Pos.X, ent.Pos.InternalY, ent.Pos.Z) || IsNear(heldUnstable, ent.Pos.X, ent.Pos.InternalY, ent.Pos.Z)) change -= Config.PlayerDrainPerSecond * dt;
                if (ent.OnGround)
                {
                    var feet = new BlockPos((int)Math.Floor(ent.Pos.X), (int)Math.Floor(ent.Pos.Y - .05),
                        (int)Math.Floor(ent.Pos.Z), ent.Pos.Dimension);
                    if (sapi.World.BlockAccessor.GetBlock(feet).Code is { Domain: "stabilityspikes" } code &&
                        code.Path.StartsWith("taintedsoil-", StringComparison.Ordinal))
                        change -= 0.002 * dt;
                }
                if (change == 0) continue;
                double cur = ent.WatchedAttributes.GetDouble("temporalStability", 1);
                double next = GameMath.Clamp(cur + change, 0, 1);
                if (next != cur) ent.WatchedAttributes.SetDouble("temporalStability", next);
            }
        }
    }
}
