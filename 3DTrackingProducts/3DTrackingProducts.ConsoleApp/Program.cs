using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;
using _3DTrackingProducts.Api.Utils;
using Microsoft.IdentityModel.Tokens;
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

        static async Task<List<Log>> GetLogsFromTag(String path)
        {
            List<Log> logs = new List<Log>(); ;
            HttpResponseMessage responseMessage = await client.GetAsync(path);
            if (responseMessage.IsSuccessStatusCode)
            {
                logs = await responseMessage.Content.ReadAsAsync<List<Log>>();
            }
            return logs;
        }

        static async Task<List<string>> GetIPAddressFromLogs(String path)
        {
            List<string> ipaddresses = new List<string>();
            HttpResponseMessage responseMessage = await client.GetAsync(path);
            if (responseMessage.IsSuccessStatusCode)
            {
                ipaddresses = await responseMessage.Content.ReadAsAsync<List<string>>();
            }
            return ipaddresses;
        }

        static async void AddTagPosition(TagPositionResource tagPosition)
        {
            HttpResponseMessage responseMessage = await client.PostAsJsonAsync($"api/tags/positions", tagPosition);
            if (responseMessage.IsSuccessStatusCode)
            {
                Console.WriteLine(responseMessage.ToString());
            }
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
                    Console.WriteLine("Empty");
                }
                else
                {
                    foreach (Tag tag in tags)
                    {
                        Console.WriteLine(tag.EPC);

                        List<Log> logs = await GetLogsFromTag($"api/logs/{tag.EPC}");

                        List<List<Log>> logsByIpAddress = LogUtils.filterLogsByIPAddress(logs);

                        while(logsByIpAddress.Count < 2)
                        {
                            logsByIpAddress.Add(new List<Log>());
                        }

                        PositionDto positionDto= CalculatePosition.Get(logsByIpAddress[0], logsByIpAddress[1], 1, 0, 0);
                        TagPositionResource tagPosition = new TagPositionResource
                        {
                            TagEPC = tag.EPC,
                            x = positionDto.LocX,
                            y = positionDto.LocY,
                        };
                        
                        AddTagPosition(tagPosition);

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