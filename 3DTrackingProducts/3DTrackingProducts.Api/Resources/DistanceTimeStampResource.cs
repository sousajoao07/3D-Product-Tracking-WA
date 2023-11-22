using System;
namespace _3DTrackingProducts.Api.Resources
{
	public class DistanceTimeStampResource
	{
		public DateTime TSControlTag1 { get; set; }
		public double DistanceCTag1 { get; set; }

        public DateTime TSControlTag2 { get; set; }
		public double DistanceCTag2 { get; set; }

        public DateTime TSLeft { get; set; }
        public double DistanceLeft { get; set; }

        public DateTime TSRight { get; set; }
        public double DistanceRight { get; set; }

        public DateTime TSHeight { get; set; }
        public double DistanceHeight { get; set; }
    }
}

