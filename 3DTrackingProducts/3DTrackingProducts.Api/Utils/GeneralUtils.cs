namespace _3DTrackingProducts.Api.Utils
{
	public class GeneralUtils
	{
        public static bool IsWithinTimeThreshold(DateTime logTimestamp, DateTime targetTimestamp)
        {
            return Math.Abs((logTimestamp - targetTimestamp).TotalSeconds) <= 30;
        }
        
        public static double FindClosestToZero(Dictionary<Guid, double> data)
        {
	        double closest = double.PositiveInfinity;
	        foreach (var pair in data)
	        {
		        double num = pair.Value;
		        if (Math.Abs(num) < Math.Abs(closest))
		        {
			        closest = num;
		        }
		        else if (Math.Abs(num) == Math.Abs(closest))
		        {
			        closest = Math.Max(closest, num);
		        }
	        }
	        return closest;
        }

        public static Guid GetIdOfClosestToZero(Dictionary<Guid, double> data, double num)
        {
	        Guid closestId = Guid.Empty; // Default value if no match is found
	        foreach (var pair in data)
	        {
		        double element = pair.Value;
		        if (Math.Abs(element) == Math.Abs(num))
		        {
			        closestId = pair.Key;
			        break; // Exit loop as we found the closest ID
		        }
	        }
	        return closestId;
        }
        
        
    }
	
}

