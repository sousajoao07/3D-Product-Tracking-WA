using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    public class Tag
    {
        [Key]
        [Required]
        public string EPC { get; set; }

        [JsonIgnore]
        public DateTime DateRegistered { get; set; } = DateTime.Now;

        /// <summary>
        /// Soft-delete flag. "Deleting" a tag hides it from GetAllTags rather than removing the row,
        /// because a real registration (RackPositionTag) or read (Log) may already reference this EPC
        /// - a hard delete would cascade them away and destroy the very history the digital-twin model
        /// is built to keep (see RackPositionTag: rows are appended, never replaced).
        /// </summary>
        public bool Deleted { get; set; } = false;

        public string ? Description { get; set; }

        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        [JsonIgnore]
        public virtual Category ? Category { get; set; }

        [JsonIgnore]
        public virtual ICollection<Log> Logs { get; set; } = new List<Log>();

        [JsonIgnore]
        public virtual ICollection<TagPosition> TagPositions  { get; set; } = new List<TagPosition>();

        [JsonIgnore]
        public virtual ICollection<RackPositionTag> RackPositionsTags { get; set; } = new List<RackPositionTag>();

        [JsonIgnore]
        public virtual ICollection<RoomTag> RoomsTags { get; set; } = new List<RoomTag>();
    }
}
