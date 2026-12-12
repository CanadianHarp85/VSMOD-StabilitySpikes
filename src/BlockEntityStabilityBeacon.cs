using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace StabilitySpikes
{
    /// <summary>Used by the Stable Beacon lamp and both spikes. The block's "tier" attribute says which.</summary>
    public class BlockEntityStabilityBeacon : BlockEntity
    {
        StabilitySpikesMod modSys;
        public SpikeTier Tier;
        public bool Unstable;
        bool showsOverlay;
        int nextRecoveryColumn;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            Tier = (SpikeTier)(Block?.Attributes?["spikeTier"].AsInt(0) ?? 0);
            modSys = api.ModLoader.GetModSystem<StabilitySpikesMod>();
            Unstable = Block?.Attributes?["unstable"].AsBool(false) ?? false;
            modSys?.AddBeacon(Pos, Tier, Unstable);
            showsOverlay = Block?.Attributes?["stabilityOverlay"].AsBool(false) ?? false;
            if (showsOverlay) modSys?.LanternOverlay?.AddLantern(Pos);
            if (api is ICoreServerAPI && Tier == SpikeTier.Empowered && !Unstable)
                RegisterGameTickListener(_ => RestoreSoil(), 30_000);
        }

        private void RestoreSoil()
        {
            if (modSys?.Config is not { } config || Tier != SpikeTier.Empowered || Unstable) return;
            var world = Api.World;
            var blocks = world.BlockAccessor;
            if (blocks.GetBlockEntity(Pos) != this) return;
            var pos = Pos.Copy();
            const int chunkSize = GlobalConstants.ChunkSize;
            int startX = Pos.X / chunkSize * chunkSize;
            int startZ = Pos.Z / chunkSize * chunkSize;
            int maximumY = System.Math.Min(blocks.MapSizeY - 1, Pos.Y + 8);
            if (config.EmpoweredMinY >= maximumY) return;
            int minimumY = System.Math.Max(0, System.Math.Max(config.EmpoweredMinY + 1, Pos.Y - 8));
            int spikeColumn = Pos.X - startX + (Pos.Z - startZ) * chunkSize;
            for (int attempt = 0; attempt < 32; attempt++)
            {
                int column = (spikeColumn + nextRecoveryColumn) % (chunkSize * chunkSize);
                nextRecoveryColumn = (nextRecoveryColumn + 1) % (chunkSize * chunkSize);
                pos.X = startX + column % chunkSize;
                pos.Z = startZ + column / chunkSize;
                for (int y = maximumY; y >= minimumY; y--)
                {
                    pos.Y = y;
                    if (!blocks.IsValidPos(pos) || blocks.GetChunkAtBlockPos(pos) == null ||
                        !IsRecoverableSoil(blocks.GetBlock(pos, BlockLayersAccess.Solid).Code)) continue;

                    string fertility = world.Rand.Next(50) == 0 ? "high" : "medium";
                    var replacement = world.GetBlock(new AssetLocation("game", $"soil-{fertility}-none"));
                    if (replacement != null) blocks.SetBlock(replacement.Id, pos);
                    return;
                }
            }
        }

        internal static bool IsRecoverableSoil(AssetLocation code)
        {
            if (code == null) return false;
            if (code.Domain == "stabilityspikes") return code.Path.StartsWith("taintedsoil-", System.StringComparison.Ordinal);
            if (code.Domain != "game") return false;

            return code.Path == "packeddirt" ||
                code.Path.StartsWith("packeddirt-", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("drypackeddirt", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("rammed-", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("devastatedsoil-", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("barrensoil", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("soil-barren-", System.StringComparison.Ordinal) ||
                code.Path.StartsWith("soil-verylow-", System.StringComparison.Ordinal);
        }

        public override void OnBlockRemoved()
        {
            modSys?.RemoveBeacon(Pos);
            if (showsOverlay) modSys?.LanternOverlay?.RemoveLantern(Pos);
            base.OnBlockRemoved();
        }

        public override void OnBlockUnloaded()
        {
            modSys?.RemoveBeacon(Pos);
            if (showsOverlay) modSys?.LanternOverlay?.RemoveLantern(Pos);
            base.OnBlockUnloaded();
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            if (modSys == null) return;
            var c = modSys.Config;
            string pre = Unstable ? "stabilityspikes:info-un" : "stabilityspikes:info-";
            dsc.AppendLine(Lang.Get(pre + "beacon", (int)c.BeaconRadius));
            if (Tier == SpikeTier.Spike) dsc.AppendLine(Lang.Get(pre + "spike", c.SpikeMinY));
            if (Tier == SpikeTier.Empowered) dsc.AppendLine(Lang.Get(pre + "empowered", c.EmpoweredMinY));
            if (Tier == SpikeTier.Empowered && !Unstable) dsc.AppendLine(Lang.Get("stabilityspikes:info-soil-recovery"));
        }
    }
}
