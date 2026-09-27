using System;

namespace _3DTrackingProducts.Api.Dtos
{
    /// <summary>
    /// One tag seen during a reading window, after the individual logs have been aggregated.
    /// </summary>
    public class TagReadingDto
    {
        public string Epc { get; set; }

        /// <summary>
        /// The tag's registered description, when it has one. The analyzer works from logs, which
        /// carry only EPCs - but an operator choosing from a list on the floor needs the product
        /// name, not 24 hex characters that differ only in their last digits.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>True when the EPC belongs to a control tag (fixed on the floor).</summary>
        public bool IsControlTag { get; set; }

        /// <summary>How many logs backed this reading - a single read is far weaker evidence than twenty.</summary>
        public int ReadCount { get; set; }

        /// <summary>Median RSSI of the window, used instead of the mean to resist outliers.</summary>
        public double MedianRssi { get; set; }

        public double MaxRssi { get; set; }

        public DateTime LastSeen { get; set; }

        /// <summary>Distance implied by <see cref="MedianRssi"/> through the path loss model.</summary>
        public double EstimatedDistance { get; set; }
    }

    /// <summary>
    /// Result of matching the RF candidates against the distance the laser actually measured.
    /// </summary>
    public class TagMatchDto
    {
        public TagReadingDto? Match { get; set; }

        /// <summary>Distance reported by the laser - the ground truth the candidates are scored against.</summary>
        public double LaserDistance { get; set; }

        /// <summary>|EstimatedDistance - LaserDistance| for the winning candidate, in meters.</summary>
        public double DistanceError { get; set; }

        /// <summary>
        /// How clearly the winner beat the runner-up, from 0 (a tie - the match is a coin flip)
        /// to 1 (no competing candidate). Low values mean the read should be repeated.
        /// </summary>
        public double Confidence { get; set; }

        /// <summary>Every candidate considered, ordered by how well it matched.</summary>
        public IList<TagReadingDto> Candidates { get; set; } = new List<TagReadingDto>();
    }
}
