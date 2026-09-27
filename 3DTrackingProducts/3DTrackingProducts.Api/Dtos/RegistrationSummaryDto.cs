namespace _3DTrackingProducts.Api.Dtos
{
    /// <summary>
    /// Counts of what the digital twin currently holds about product placement.
    /// </summary>
    public class RegistrationSummaryDto
    {
        /// <summary>Distinct products with at least one position on record.</summary>
        public int ProductsPlaced { get; set; }

        /// <summary>Total registrations, including re-scans of the same product.</summary>
        public int Registrations { get; set; }
    }
}
