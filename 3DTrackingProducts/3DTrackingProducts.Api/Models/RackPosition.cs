using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class RackPosition
    {
        [Key]
        public int Id { get; set; }

        public int Line { get; set; }

        public int Column { get; set; }

        public float Distance { get; set; }

        [Required]
        public string EPC { get; set; }

        [ForeignKey("EPC")]
        [JsonIgnore]
        public virtual ControlTag? ControlTag { get; set; }

        public int RackId { get; set; }

        [ForeignKey("RackId")]
        [JsonIgnore]
        public virtual Rack? Rack { get; set; }

        [JsonIgnore]
        public virtual ICollection<RackPositionTag> RackPositionsTags { get; set; } = new List<RackPositionTag>();
    }
}
