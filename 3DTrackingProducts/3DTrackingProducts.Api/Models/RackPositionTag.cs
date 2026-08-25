using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class RackPositionTag
    {
        [Key]
        public int Id { get; set; }

        public int RackPositionId { get; set; }

        [ForeignKey("RackPositionId")]
        [JsonIgnore]
        public virtual RackPosition? RackPosition { get; set; }

        [Required]
        public string TagEpc { get; set; }

        [ForeignKey("TagEpc")]
        [JsonIgnore]
        public virtual Tag? Tag { get; set; }

        public float Distance { get; set; }

        public DateTime Created { get; set; } = DateTime.Now;
    }
}
