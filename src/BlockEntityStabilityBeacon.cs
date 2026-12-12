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
            var world = Api.World;
            var blocks = world.BlockAccessor;
            var pos = Pos.Copy();
            int startX = Pos.X & ~31;
            int startZ = Pos.Z & ~31;
            int minimumY = System.Math.Max(modSys.Config.EmpoweredMinY + 1, Pos.Y - 8);
            int maximumY = System.Math.Min(blocks.MapSizeY - 1, Pos.Y + 8);
            for (int attempt = 0; attempt < 16; attempt++)
            {
                pos.X = startX + world.Rand.Next(32);
                pos.Z = startZ + world.Rand.Next(32);
                for (int y = maximumY; y >= minimumY; y--)
                {
                    pos.Y = y;
                    if (!IsRecoverableSoil(blocks.GetBlock(pos).Code)) continue;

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
