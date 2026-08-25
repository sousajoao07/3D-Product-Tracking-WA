using System;

namespace _3DTrackingProducts.Api.Dtos
{
    public class RackDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Lines { get; set; }
        public int Columns { get; set; }
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public Guid RoomId { get; set; }
        public string? Room { get; set; }
    }
}
