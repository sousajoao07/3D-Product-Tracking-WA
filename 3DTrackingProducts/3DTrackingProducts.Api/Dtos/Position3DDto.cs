using System;
namespace _3DTrackingProducts.Api.Dtos
{
    public class Position3DDto
    {
        public double RelTagX { get; set; }
        public double RelTagY { get; set; }
        //public double RelTagZ { get; set; }
        public double AbsTagX { get; set; }
        public double AbsTagY { get; set; }
        public double AbsTagZ { get; set; }
        public string TagEPC { get; set; }
        public double Distance1 { get; set; }
        public double Distance2 { get; set; }
        public double Distance3 { get; set; }

    }
}

