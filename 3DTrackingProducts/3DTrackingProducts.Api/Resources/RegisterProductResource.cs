using System;

namespace _3DTrackingProducts.Api.Resources
{
    /// <summary>
    /// The final post of a registration: the operator aimed at the control tag marking a rack slot,
    /// then at the product, and the laser measured how far apart they are.
    /// </summary>
    public class RegisterProductResource
    {
        /// <summary>EPC of the control tag fixed on the floor, which identifies the rack position.</summary>
        public string ControlTagEpc { get; set; }

        /// <summary>EPC of the product tag being stored at that position.</summary>
        public string TagEpc { get; set; }

        /// <summary>Distance measured between the control tag and the product, in meters.</summary>
        public float Distance { get; set; }
    }
}
