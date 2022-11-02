using System.Net.Http.Headers;

using HttpClient client = new();

await ProcessRepositoriesAsync(client);

static async Task ProcessRepositoriesAsync(HttpClient client)
{
    //var json = await client.GetStringAsync(
    //     "http://www.rfideep.com");
    //Console.Write(json);
    string postParams = "";
    StringContent httpContent = new StringContent(postParams);

    await client.PostAsync($"http://www.rfideep.com", httpContent);
}

    


//Reference Documentation - https://learn.microsoft.com/en-us/dotnet/csharp/tutorials/console-webapiclient