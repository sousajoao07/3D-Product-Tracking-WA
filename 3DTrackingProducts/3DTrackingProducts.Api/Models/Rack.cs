using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class Rack
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public int Lines { get; set; }

        public int Columns { get; set; }

        public double PositionX { get; set; }

        public double PositionY { get; set; }

        [Required]
        public Guid RoomId { get; set; }

        [ForeignKey("RoomId")]
        [JsonIgnore]
        public virtual Room? Room { get; set; }

        [JsonIgnore]
        public virtual ICollection<RackPosition> Positions { get; set; } = new List<RackPosition>();
    }
}
