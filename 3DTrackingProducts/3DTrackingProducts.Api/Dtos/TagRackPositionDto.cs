using System;

namespace _3DTrackingProducts.Api.Dtos
{
    public class TagRackPositionDto
    {
        public string TagEpc { get; set; }
        public int Line { get; set; }
        public int Column { get; set; }
        public float Distance { get; set; }
        public DateTime Created { get; set; }

        public int RackId { get; set; }
        public string RackName { get; set; }
        public int RackLines { get; set; }
        public int RackColumns { get; set; }
        public double RackPosX { get; set; }
        public double RackPosY { get; set; }

        public Guid RoomId { get; set; }
        public string? RoomName { get; set; }
        public double RoomWidth { get; set; }
        public double RoomLength { get; set; }
    }
}
