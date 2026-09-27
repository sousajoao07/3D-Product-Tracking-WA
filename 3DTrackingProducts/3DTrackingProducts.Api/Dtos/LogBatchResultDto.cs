using System;

namespace _3DTrackingProducts.Api.Dtos
{
    /// <summary>
    /// Outcome of a batch of reads posted by the reader service. Every entry is accounted for, so
    /// the reader can tell how many reads were stored and how many were dropped as unknown tags.
    /// </summary>
    public class LogBatchResultDto
    {
        public int Received { get; set; }

        public int Accepted { get; set; }

        /// <summary>
        /// Reads of EPCs this system does not know. Expected in normal operation - an antenna hears
        /// whatever passes by - so these are dropped rather than treated as errors.
        /// </summary>
        public int IgnoredUnknownTag { get; set; }
    }
}
