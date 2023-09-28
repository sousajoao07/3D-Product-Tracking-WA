namespace _3DTrackingProducts.Api.Resources
{
    public class TagPositionResource
    {
        public string TagEPC { get; set; }

        public double x { get; set; }

        public double y { get; set; }

        public Guid ParAntennaId { get; set; }
    }
}
