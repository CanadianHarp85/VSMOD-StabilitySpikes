namespace StabilitySpikes
{
    public class SpikeConfig
    {
        /// <summary>Radius (blocks) around a Stable Beacon, Stability Spike or Empowered Spike in which players regain stability.</summary>
        public float BeaconRadius = 6f;
        /// <summary>Player temporal stability restored per second inside that radius (0.01 = 1% per second).</summary>
        public float PlayerRecoveryPerSecond = 0.01f;

        /// <summary>Player temporal stability lost per second near an Unstable Beacon, Instability Spike or Instability Lantern.</summary>
        public float PlayerDrainPerSecond = 0.01f;
        /// <summary>Instability Spike: ground stability in its chunk (above SpikeMinY) is capped at this. Below 1 drains players.</summary>
        public float InstabilitySpikeStability = 0.5f;
        /// <summary>Empowered Instability Spike: ground stability in its chunk (above EmpoweredMinY) is capped at this.</summary>
        public float EmpoweredInstabilitySpikeStability = 0.2f;
        /// <summary>Rifts that spawn within this many blocks of a placed Unstable Beacon (or spike/lantern) are moved next to it instead.</summary>
        public float RiftAttractRange = 64f;

        /// <summary>Stability Spike: protects its chunk above this Y level.</summary>
        public int SpikeMinY = 60;
        /// <summary>Stability Spike: entity codes it stops spawning in its chunk (wildcards allowed).</summary>
        public string[] SpikeBlockedEntities = new[] { "drifter-*" };

        /// <summary>Empowered Spike: protects its chunk above this Y level.</summary>
        public int EmpoweredMinY = 0;
        /// <summary>Empowered Spike: entity codes it stops spawning in its chunk. Use "*" to stop every creature.</summary>
        public string[] EmpoweredBlockedEntities = new[] { "drifter-*", "bowtorn-*", "shiver-*" };

        /// <summary>Share of stability loss that is cancelled while you hold a Stable Beacon (or Stability Lantern) in either hand. 0.5 = loss is halved.</summary>
        public float HeldBeaconLossReduction = 0.5f;
        /// <summary>With a Stable Beacon (or Stability Lantern) in both hands, your stability never drops below this.</summary>
        public float BothHandsMinStability = 0.5f;
        /// <summary>Extra stability loss while holding an Unstable Beacon (or Instability Lantern). 1 = loss is doubled.</summary>
        public float HeldUnstableBeaconLossIncrease = 1f;
        /// <summary>With an Unstable Beacon (or Instability Lantern) in both hands, your stability never rises above this.</summary>
        public float BothHandsUnstableMaxStability = 0.5f;
        /// <summary>A placed beacon, spike or lantern breaks any rift within this many blocks...</summary>
        public float RiftBreakRadius = 6f;
        /// <summary>...after the rift has been in range for this many seconds.</summary>
        public float RiftBreakSeconds = 20f;

        /// <summary>Creatures that hate placed Stable Beacons, Stability Spikes and Stability Lanterns and try to break them.</summary>
        public string[] BeaconHaters = new[] { "drifter-*", "shiver-*", "bowtorn-*" };
        /// <summary>How far (blocks) those creatures notice a placed beacon, spike or lantern.</summary>
        public float BeaconHaterRange = 16f;
        /// <summary>Hits needed to break a Stable Beacon / Stability Lantern, a Stability Spike, and an Empowered Spike.</summary>
        public int BeaconHitsToBreak = 6;
        public int SpikeHitsToBreak = 12;
        public int EmpoweredSpikeHitsToBreak = 20;
        /// <summary>Whether a block broken by creatures drops itself.</summary>
        public bool DropWhenBrokenByCreatures = true;

        /// <summary>Stability Lantern: radius (blocks) of the stability overlay. Client side.</summary>
        public int LanternOverlayRadius = 12;
        /// <summary>Stability Lantern: a placed lantern shows its overlay while you are within this many blocks of it. Client side.</summary>
        public float PlacedLanternViewRange = 16f;
        /// <summary>Overlay opacity (0-255) for stable ground, unstable ground and the edges of unstable areas.</summary>
        public int OverlayStableAlpha = 30;
        public int OverlayUnstableAlpha = 35;
        public int OverlayEdgeAlpha = 110;
    }
}
