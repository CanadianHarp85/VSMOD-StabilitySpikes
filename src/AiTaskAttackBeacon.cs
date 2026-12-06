using System;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace StabilitySpikes
{
    /// <summary>
    /// Drifters, shivers and bowtorn walk to the nearest placed Stable Beacon, Stability Spike or
    /// Stability Lantern and hit it until it breaks. Runs below attacking players in priority.
    /// </summary>
    public class AiTaskAttackBeacon : AiTaskBase
    {
        public const string TaskId = "stabilityspikes-attackbeacon";

        readonly StabilitySpikesMod mod;
        BlockPos targetPos;
        Vec3d targetVec;
        bool stuck, reached;
        long lastHitMs;
        float moveSpeed = 0.03f;
        // Drifter, shiver and bowtorn melee animations; the first one the creature has is used.
        static readonly string[] AttackAnims = { "standattack", "bite", "swipe", "stab", "attack" };

        public AiTaskAttackBeacon(EntityAgent entity, JsonObject taskConfig, JsonObject aiConfig, StabilitySpikesMod mod)
            : base(entity, taskConfig, aiConfig)
        {
            this.mod = mod;
            Id = TaskId;
            Priority = 1.4f;       // below melee attack / seek player, above wandering
            Slot = 0;
            MinCooldownMs = 1500;
            MaxCooldownMs = 3000;
            timeout = TimeSpan.FromSeconds(40);
        }

        public override bool ShouldExecute()
        {
            if (entity.World.Side != EnumAppSide.Server || IsOnCooldown()) return false;
            if (!entity.Alive) return false;
            var centers = mod.BeaconCenters;
            if (centers.Length == 0) return false;

            double range2 = mod.Config.BeaconHaterRange * mod.Config.BeaconHaterRange;
            Vec3d best = null;
            double bestD = range2;
            var pos = entity.Pos.XYZ;
            foreach (var c in centers)
            {
                double d = c.SquareDistanceTo(pos);
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null) { ResetCooldown(); return false; }

            targetVec = best;
            targetPos = new BlockPos((int)Math.Floor(best.X), (int)Math.Floor(best.Y), (int)Math.Floor(best.Z), 0);
            return true;
        }

        public override void StartExecute()
        {
            base.StartExecute();
            stuck = false;
            reached = false;
            pathTraverser.NavigateTo_Async(targetVec, moveSpeed, 1.4f, () => reached = true, () => stuck = true, () => stuck = true);
        }

        public override bool ContinueExecute(float dt)
        {
            if (!base.ContinueExecute(dt) || stuck || timeoutExceeded()) return false;
            if (!mod.IsHatedBeaconAt(targetPos)) return false;

            double dist = entity.Pos.SquareDistanceTo(targetVec);
            if (dist > 2.2 * 2.2) return true;   // still walking

            if (pathTraverser.Active) pathTraverser.Stop();
            entity.Pos.Yaw = (float)Math.Atan2(targetVec.X - entity.Pos.X, targetVec.Z - entity.Pos.Z);

            long now = entity.World.ElapsedMilliseconds;
            if (now - lastHitMs >= 1200)
            {
                lastHitMs = now;
                foreach (var code in AttackAnims)
                {
                    if (entity.AnimManager.StartAnimation(code)) break;
                }
                mod.HitBeacon(targetPos);
            }
            return true;
        }

        public override void FinishExecute(bool cancelled)
        {
            base.FinishExecute(cancelled);
            pathTraverser.Stop();
        }
    }
}
