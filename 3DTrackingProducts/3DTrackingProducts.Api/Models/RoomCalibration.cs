using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _3DTrackingProducts.Api.Models
{
    /// <summary>
    /// The RSSI-to-distance calibration measured in one room. How fast the signal decays depends on
    /// the metal and walls around the antenna, so a room with its own calibration uses it instead of
    /// the built-in table in RfidDistanceCalculator.
    ///
    /// Only the measurements are stored. The model is fitted from them whenever it is needed, with the
    /// same code that fits the built-in table, so the stored points and the behaviour cannot drift apart.
    ///
    /// Calibrations are never overwritten or deleted. Applying a new one closes the current one
    /// (<see cref="DeactivatedAt"/>), so each row records when it was in force, and a past session can
    /// be replayed with the calibration it actually ran under.
    /// </summary>
    public class RoomCalibration
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public Guid RoomId { get; set; }

        [ForeignKey("RoomId")]
        [JsonIgnore]
        public virtual Room? Room { get; set; }

        public DateTime AppliedAt { get; set; } = DateTime.Now;

        /// <summary>When it stopped being used. Null while it is the room's active calibration.</summary>
        public DateTime? DeactivatedAt { get; set; }

        /// <summary>The conditions it was measured under (TX power, posture, range), for the record.</summary>
        public string? Notes { get; set; }

        [NotMapped]
        public bool IsActive => DeactivatedAt == null;

        public virtual ICollection<RoomCalibrationPoint> Points { get; set; } = new List<RoomCalibrationPoint>();
    }

    /// <summary>The median RSSI heard from a tag held at a known distance.</summary>
    public class RoomCalibrationPoint
    {
        [Key]
        public int Id { get; set; }

        public int RoomCalibrationId { get; set; }

        [ForeignKey("RoomCalibrationId")]
        [JsonIgnore]
        public virtual RoomCalibration? RoomCalibration { get; set; }

        public double Distance { get; set; }

        public double Rssi { get; set; }
    }
}
