using System;

namespace _3DTrackingProducts.Api.Dtos
{
    public class RackPositionDto
    {
        public int Id { get; set; }
        public int Line { get; set; }
        public int Column { get; set; }
        public float Distance { get; set; }
        public string Epc { get; set; }
        public RackDto? Rack { get; set; }
        public IList<RackPositionTagDto> RackPositionsTags { get; set; } = new List<RackPositionTagDto>();
    }

    public class RackPositionTagDto
    {
        /// <summary>Identifies the registration so a mis-scan can be undone.</summary>
        public int Id { get; set; }

        public int RackPositionId { get; set; }
        public string TagEpc { get; set; }
        public float Distance { get; set; }
        public DateTime Created { get; set; }
    }
}
