using _3DTrackingProducts.Api.Dtos;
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
        private static int miliseconds = 60000; 
        private static int minutes = (miliseconds / 1000) / 60;

        static async Task<List<TagDto>> GetAllTags()
        {
            List<TagDto> tags = new List<TagDto>();
            HttpResponseMessage responseMessage = await client.GetAsync("api/tags/all");
            if (responseMessage.IsSuccessStatusCode)
            {
                tags = await responseMessage.Content.ReadAsAsync<List<TagDto>>();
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
                Console.WriteLine($"ERROR - {responseMessage.ToString()}");
            }
        }

        static async Task<CalculatePositionDto?> CalculatePosition(CalculatePositionResource calculatePosition)
        {
            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"logs/position", calculatePosition);
            if (responseMessage.IsSuccessStatusCode)
            {
                return await responseMessage.Content.ReadAsAsync<CalculatePositionDto>();
            }

            Console.WriteLine($"ERROR - {responseMessage.ToString()}");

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

                        CalculatePositionResource calculatePositionResource = new CalculatePositionResource
                        {
                            epc = tag.Epc,
                            minutes = minutes
                        };

                        CalculatePositionDto? calculatePosition = await CalculatePosition(calculatePositionResource);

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