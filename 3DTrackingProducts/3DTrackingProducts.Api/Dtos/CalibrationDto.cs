using System;

namespace _3DTrackingProducts.Api.Dtos
{
    /// <summary>What the antenna heard from one tag while it sat at a known distance.</summary>
    public class CalibrationCaptureDto
    {
        public string Epc { get; set; }

        /// <summary>The distance the tag was actually at, as told to the endpoint.</summary>
        public double Distance { get; set; }

        /// <summary>Median RSSI over the window - this is the value to record for this distance.</summary>
        public double Rssi { get; set; }

        public int ReadCount { get; set; }

        /// <summary>
        /// Spread between the weakest and strongest read. A wide spread means the tag was not being
        /// held steadily, or reflections are dominating, and the point is worth re-taking.
        /// </summary>
        public double RssiSpread { get; set; }

        /// <summary>Set when the sample is too thin or too noisy to be worth keeping.</summary>
        public string? Warning { get; set; }
    }

    /// <summary>How one measured point compares against the model fitted to all of them.</summary>
    public class CalibrationPointFitDto
    {
        public double MeasuredDistance { get; set; }

        public double MeasuredRssi { get; set; }

        public double PredictedDistance { get; set; }

        /// <summary>Absolute error in meters between predicted and measured distance.</summary>
        public double ErrorMeters { get; set; }

        public double ErrorPercent { get; set; }
    }

    /// <summary>The result of fitting the path loss model to a set of measurements.</summary>
    public class CalibrationFitDto
    {
        public double ReferenceRssi { get; set; }

        public double PathLossExponent { get; set; }

        public double WorstErrorPercent { get; set; }

        public IList<CalibrationPointFitDto> Points { get; set; } = new List<CalibrationPointFitDto>();

        /// <summary>Plain-language read on whether this calibration is good enough to adopt.</summary>
        public string Verdict { get; set; }

        /// <summary>Ready to paste over CalibrationPoints in RFIDDistanceCalculator.cs.</summary>
        public string CalibrationPointsSnippet { get; set; }
    }

    /// <summary>
    /// A calibration of a room and where it came from: the one it is using now, or an entry of its
    /// history.
    /// </summary>
    public class CalibrationInForceDto : CalibrationFitDto
    {
        /// <summary>The room asked about, or null when only the built-in calibration was asked for.</summary>
        public Guid? RoomId { get; set; }

        /// <summary>
        /// True when the room has its own calibration; false when it falls back to the built-in
        /// table in RFIDDistanceCalculator.cs.
        /// </summary>
        public bool IsRoomCalibration { get; set; }

        /// <summary>The room calibration's id, for re-applying it later. Null for the built-in one.</summary>
        public int? CalibrationId { get; set; }

        /// <summary>When the room's calibration was applied. Null for the built-in one.</summary>
        public DateTime? AppliedAt { get; set; }

        /// <summary>When it was replaced or dropped. Null while it is in force.</summary>
        public DateTime? DeactivatedAt { get; set; }

        public bool IsActive { get; set; }

        /// <summary>The conditions it was measured under, as noted when it was applied.</summary>
        public string? Notes { get; set; }
    }
}
