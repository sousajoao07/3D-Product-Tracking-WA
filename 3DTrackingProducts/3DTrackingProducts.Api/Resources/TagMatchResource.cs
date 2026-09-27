using System;

namespace _3DTrackingProducts.Api.Resources
{
    public class TagMatchResource
    {
        /// <summary>Distance measured by the laser mounted on the antenna, in meters.</summary>
        public double LaserDistance { get; set; }

        /// <summary>How much reading activity to consider, in seconds, counted back from the newest read.</summary>
        public int WindowSeconds { get; set; } = 10;

        /// <summary>
        /// When set, the window starts here instead of counting <see cref="WindowSeconds"/> back.
        /// The scan flow passes the <c>lastSeen</c> of the control tag read in step 1, so the product
        /// match only considers reads taken after the operator stopped aiming at the floor.
        /// </summary>
        public DateTime? Since { get; set; }

        /// <summary>
        /// How long the reader may have been silent before its last reads are considered stale.
        /// Guards against matching against a previous aiming position when the reader stops posting.
        /// </summary>
        public int? MaxAgeSeconds { get; set; }

        /// <summary>How far a candidate may sit from the laser reading and still be considered, in meters.</summary>
        public double? ToleranceMeters { get; set; }

        /// <summary>Reads below this count are treated as noise.</summary>
        public int? MinimumReadCount { get; set; }

        /// <summary>
        /// The room being scanned, so candidate distances use that room's calibration. The scan flow
        /// knows it from the rack of the control tag read in step 1. Without it the built-in
        /// calibration is used.
        /// </summary>
        public Guid? RoomId { get; set; }

        /// <summary>Restrict to a single reader by IP, when more than one is running.</summary>
        public string? IpAddress { get; set; }
    }
}
