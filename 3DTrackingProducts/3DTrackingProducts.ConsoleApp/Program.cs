using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using _3DTrackingProducts.Api.Utils;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Http.Headers;

namespace _3DTrackingProducts.ConsoleApp
{
    class Program
    {
        static HttpClient client = new HttpClient();

        static async Task<List<Tag>> GetAllTags(String path)
        {
            List<Tag> tags = new List<Tag>();
            HttpResponseMessage responseMessage = await client.GetAsync(path);
            if (responseMessage.IsSuccessStatusCode)
            {
                tags = await responseMessage.Content.ReadAsAsync<List<Tag>>();
            }
            return tags;
        }

        static async Task<List<Log>> GetLogsWithEPCFromIPAddress(string epc,string ipaddress)
        {
            HttpResponseMessage responseMessage = await client.GetAsync($"tags /{epc}/ logs / ips /{ipaddress}");
            if (responseMessage.IsSuccessStatusCode)
            {
                return await responseMessage.Content.ReadAsAsync<List<Log>>();
            }
            return new List<Log>();
        }

        static async Task<List<PairAntenna>> GetAllPairAntennas()
        {
            HttpResponseMessage responseMessage = await client.GetAsync("api/antennas/all");

            if (responseMessage.IsSuccessStatusCode)
            {
                return await responseMessage.Content.ReadAsAsync<List<PairAntenna>>();
            }

            return new List<PairAntenna>();
        }

        static async void AddTagPosition(TagPositionResource tagPosition)
        {
            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"api/tags/positions", tagPosition);
            if (responseMessage.IsSuccessStatusCode)
            {
                Console.WriteLine(responseMessage.ToString());
            }
        }

        static async Task<CalculatePosition?> CalculatePosition(CalculatePositionResource calculatePosition)
        {
            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"logs/position", calculatePosition);
            if (responseMessage.IsSuccessStatusCode)
            {
                return await responseMessage.Content.ReadAsAsync<CalculatePosition>();
            }

            return null;  
        }


        static void Main()
        {
            client.BaseAddress = new Uri("https://localhost:7168/");
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            while (true)
            {
                RunAsync().GetAwaiter().GetResult();
                Thread.Sleep(60000);
            }
        }

        static async Task RunAsync()
        {
            
            Console.WriteLine("Begin Task");
            try
            {
                
                List<Tag> tags = await GetAllTags("api/tags/all");
                if (tags.IsNullOrEmpty())
                {
                    Console.WriteLine("No tags registered");
                }
                else
                {
                    foreach (Tag tag in tags)
                    {
                        Console.WriteLine(tag.EPC);

                        List<PairAntenna> pairAntennas = await GetAllPairAntennas();

                        if (pairAntennas.IsNullOrEmpty())
                        {
                            Console.WriteLine("No pair antenna found");
                        }
                        else
                        {
                            foreach(PairAntenna pairAntenna in pairAntennas)
                            {
                                CalculatePositionResource calculatePositionResource = new CalculatePositionResource
                                {
                                    epc = tag.EPC,
                                    pairAntenna = new PairAntennaResource
                                    {
                                        antenna01IP = pairAntenna.antenna01IP,
                                        antenna02IP = pairAntenna.antenna02IP,
                                        antenna01X = pairAntenna.antenna01X,
                                        antenna02X = pairAntenna.antenna02X,
                                        antenna01Y = pairAntenna.antenna01Y,
                                        antenna02Y = pairAntenna.antenna02Y,
                                        idRoom = pairAntenna.idRoom
                                    }
                                };

                                CalculatePosition? calculatePosition = await CalculatePosition(calculatePositionResource);
                                
                                if(calculatePosition != null)
                                {
                                    TagPositionResource tagPosition = new TagPositionResource
                                    {
                                        TagEPC = tag.EPC,
                                        x = calculatePosition.LocX,
                                        y = calculatePosition.LocY,
                                    };

                                    AddTagPosition(tagPosition);
                                }
                                else
                                {
                                    Console.WriteLine($"Position of tag was not found for ipaddresses: ip = {pairAntenna.antenna01IP}; point = ({pairAntenna.antenna01X},{pairAntenna.antenna01Y}) and ip = {pairAntenna.antenna02IP}; point = ({pairAntenna.antenna02X},{pairAntenna.antenna02Y})");
                                }
                            }
                        }
                    }
                }

                Console.WriteLine("End Task");
                
            }
            catch (IOException e)
            {
                Console.WriteLine(e.StackTrace);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                Console.WriteLine(e.StackTrace);
            }
        }
    }
}