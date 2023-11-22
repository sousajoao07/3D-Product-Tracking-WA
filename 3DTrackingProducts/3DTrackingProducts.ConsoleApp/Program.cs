using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Migrations;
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
        private static int miliseconds = 5000; 

        static async Task<List<TagDto>> GetAllTags()
        {
            List<TagDto> tags = new List<TagDto>();
            HttpResponseMessage responseMessage = await client.GetAsync("api/tags/all");
            if (responseMessage.IsSuccessStatusCode)
            {
                tags = await responseMessage.Content.ReadAsAsync<List<TagDto>>();
            }
            else
            {
                Console.WriteLine($"ERROR GET ALL TAGS - {responseMessage.Content.ReadAsStringAsync().Result}");
            }
            return tags;
        }

        static async void AddTagPosition(TagPositionResource tagPosition)
        {
            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"api/tags/positions", tagPosition);
            if (responseMessage.IsSuccessStatusCode)
            {
                Console.WriteLine(responseMessage.ToString());
            }
            else
            {
                Console.WriteLine($"ERROR ADD TAG POSITION- {responseMessage.ToString()}");
            }
        }

        static async Task<CalculatePositionDto?> CalculatePosition(string epc)
        {
            HttpResponseMessage responseMessage = await client.GetAsync($"api/tags/{epc}/position");
            if (responseMessage.IsSuccessStatusCode)
            {
                return await responseMessage.Content.ReadAsAsync<CalculatePositionDto>();
            }
            else
            {

                Console.WriteLine($"ERROR GET TAG POSITION - {responseMessage.Content.ReadAsStringAsync().Result}");

            }

            return null;  
        }

        static async Task PostLog(string tagEPC)
        {
            var logResource = new LogResource
            {
                TagEPC = tagEPC,
                IPAddress = "192.168.1.10",
                RSSI = 80,
                Angle = 0
            };

            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"/api/logs", logResource);

            if (responseMessage.IsSuccessStatusCode)
            {
                Console.WriteLine(responseMessage.StatusCode);
            }
            else
            {
                Console.WriteLine($"ERROR POST TAG LOG - {responseMessage.Content.ReadAsStringAsync().Result}");
            }
        }


        static async Task Main()
        {
            client.BaseAddress = new Uri("https://localhost:7168/");
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            while (true)
            {
                await PostLog("EPC1");
                //await PostLog("EPC2");
                //await PostLog("EPC_X");

                //RunAsync().GetAwaiter().GetResult();
                Thread.Sleep(miliseconds);
            }
        }

        static async Task RunAsync()
        {
            
            Console.WriteLine("Begin Task");
            try
            {

                List<TagDto> tags = await GetAllTags();
                if (tags.IsNullOrEmpty())
                {
                    Console.WriteLine("No tags registered");
                }
                else
                {
                    foreach (TagDto tag in tags)
                    {
                        Console.WriteLine(tag.Epc);

                        CalculatePositionDto? calculatePosition = await CalculatePosition(tag.Epc);

                        if (calculatePosition != null)
                        {
                            TagPositionResource tagPosition = new TagPositionResource
                            {
                                TagEPC = tag.Epc,
                                x = calculatePosition.locX,
                                y = calculatePosition.locY,
                                ParAntennaId = calculatePosition.pairAntenna.Id
                            };

                            AddTagPosition(tagPosition);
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