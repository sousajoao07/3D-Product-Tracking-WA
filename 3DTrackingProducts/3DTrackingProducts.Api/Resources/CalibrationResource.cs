using System;

namespace _3DTrackingProducts.Api.Resources
{
    /// <summary>Asks what the antenna is hearing from a tag held at a known distance.</summary>
    public class CalibrationCaptureResource
    {
        /// <summary>The distance the tag is actually at, in meters. Measure it with the laser.</summary>
        public double Distance { get; set; }

        /// <summary>
        /// The tag to measure. Leave empty to take whichever tag is being heard most strongly,
        /// which is normally the one being aimed at.
        /// </summary>
        public string? Epc { get; set; }

        public int WindowSeconds { get; set; } = 10;

        public string? IpAddress { get; set; }
    }

    public class CalibrationPointResource
    {
        public double Distance { get; set; }

        public double Rssi { get; set; }
    }

    /// <summary>The measurements to fit the path loss model to.</summary>
    public class CalibrationFitResource
    {
        public IList<CalibrationPointResource> Points { get; set; } = new List<CalibrationPointResource>();
    }

    /// <summary>The measurements to make a room's calibration, and what they were measured under.</summary>
    public class RoomCalibrationResource : CalibrationFitResource
    {
        /// <summary>Optional: TX power, posture, range - whatever explains these numbers later.</summary>
        public string? Notes { get; set; }
    }
}
