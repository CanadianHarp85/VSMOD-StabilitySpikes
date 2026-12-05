using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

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
        }
    }
}
