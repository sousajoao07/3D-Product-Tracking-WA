using System;

namespace _3DTrackingProducts.Api.Dtos
{
    public class TagRackPositionDto
    {
        /// <summary>
        /// Id of the registration itself (RackPositionTag), so a single entry of a tag's position
        /// history can be addressed - DELETE /api/rackPositions/tags/{id}.
        /// </summary>
        public int Id { get; set; }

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
