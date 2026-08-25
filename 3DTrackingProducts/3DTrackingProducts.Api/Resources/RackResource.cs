using System;
namespace _3DTrackingProducts.Api.Resources
{
    public class RackResource
    {
        public string Name { get; set; }
        public int Lines { get; set; }
        public int Columns { get; set; }
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public Guid RoomId { get; set; }
    }
}
