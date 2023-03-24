using System;
namespace _3DTrackingProducts.Api.Resources
{
	public class Calculate3DPositionResource
	{
		public Guid TagId_Left { get; set; }
		public Guid TagId_Right { get; set; }
		public double Distance_Left { get; set; }
		public double Distance_Right { get; set; }
		public double Distance_Hight { get; set; }
	}
}

