using System;
namespace _3DTrackingProducts.Api.Resources
{
	public class DistanceTimeStampResource
	{
		public double DistanceLeft { get; set; }
		public double DistanceRight { get; set; }
		public double DistanceHeight { get; set; }
		public DateTime TSLeft { get; set; }
        public DateTime TSRight{ get; set; }
		public DateTime TSHeight { get; set; }
    }
}

