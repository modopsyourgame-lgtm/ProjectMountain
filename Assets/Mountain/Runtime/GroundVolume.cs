using System;

namespace ProjectMountain
{
    public struct GroundVolume
    {
        public const int KindCount = 4;
        public double Soil { get; private set; }
        public double Gravel { get; private set; }
        public double Rock { get; private set; }
        public double Granite { get; private set; }
        public double Total => Soil + Gravel + Rock + Granite;

        public double this[GroundKind kind] => kind switch
        {
            GroundKind.Soil => Soil,
            GroundKind.Gravel => Gravel,
            GroundKind.Rock => Rock,
            GroundKind.Granite => Granite,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal void Add(GroundKind kind, double cubicMeters)
        {
            switch (kind)
            {
                case GroundKind.Soil: Soil += cubicMeters; break;
                case GroundKind.Gravel: Gravel += cubicMeters; break;
                case GroundKind.Rock: Rock += cubicMeters; break;
                case GroundKind.Granite: Granite += cubicMeters; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    public enum DigResult { Empty, ToolRequired, BagFull, Removed }
}
