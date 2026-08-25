using System;

namespace _3DTrackingProducts.Api.Dtos
{
    /// <summary>
    /// Outcome of a batch of reads posted by the reader service. Every entry is accounted for, so
    /// the reader can tell the difference between "nothing was stored because the tags are unknown"
    /// and "nothing was stored because the antenna is not registered".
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

        /// <summary>
        /// Reads from a reader IP that is not registered as an antenna. This is a configuration
        /// problem, so the offending addresses are named.
        /// </summary>
        public int RejectedUnknownAntenna { get; set; }

        public IList<string> UnknownAntennaIps { get; set; } = new List<string>();
    }
}
