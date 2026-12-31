using System.Net.Http.Json;
using DrySpool.Shared.Dtos;

namespace Drybox.Client.Clients;

public interface IDeviceClient
{
    public Task<IEnumerable<DeviceDto>> GetDevices(CancellationToken token = default);
}

public class DeviceClient : IDeviceClient
{
    private readonly HttpClient _httpClient;

    public DeviceClient(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient();
    }

    public async Task<IEnumerable<DeviceDto>> GetDevices(CancellationToken token = default)
    {
        try
        {
            IEnumerable<DeviceDto>? response = await _httpClient.GetFromJsonAsync<IEnumerable<DeviceDto>>("", cancellationToken: token);
            
            
        }
        catch (Exception e)
        {
            
        }
        
        throw new NotImplementedException();
    }
}