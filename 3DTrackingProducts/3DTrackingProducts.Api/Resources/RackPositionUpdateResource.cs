using System;
namespace _3DTrackingProducts.Api.Resources
{
    public class RackPositionUpdateResource
    {
        public int Line { get; set; }
        public int Column { get; set; }
        public float Distance { get; set; }
    }
}
