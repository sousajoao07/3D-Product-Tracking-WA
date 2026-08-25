namespace _3DTrackingProducts.Api.Resources;

public class MeasurementResource
{
    public string ControlEPC1 { get; set; } 
    public string ControlEPC2 { get; set; }
    public double Distance1 { get; set; }
    public double Distance2 { get; set; }
    public DateTime ReadTime1 { get; set; }
    public DateTime ReadTime2 { get; set; }
}