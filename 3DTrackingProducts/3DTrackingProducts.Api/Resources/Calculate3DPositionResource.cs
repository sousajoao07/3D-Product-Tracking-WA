using System;
namespace _3DTrackingProducts.Api.Resources
{
	public class Calculate3DPositionResource
	{
		public string TagEPC_Left { get; set; }
		public string TagEPC_Right { get; set; }
		public double Distance_Left { get; set; }
		public double Distance_Right { get; set; }
		public double Distance_Hight { get; set; }
	}
}

