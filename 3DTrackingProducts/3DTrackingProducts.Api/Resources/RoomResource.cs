namespace _3DTrackingProducts.Api.Resources
{
    public class RoomResource
    {
        public string antenna01IP { get; set; }

        public string antenna02IP { get; set; }

        public double antenna01X { get; set; }

        public double antenna02X { get; set; }

        public double roomLength { get; set; }

        public double roomWidth { get; set; }

        public byte[] image { get; set; }
    }
}
