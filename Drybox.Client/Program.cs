using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Drybox.Client;
using Drybox.Client.Clients;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var baseAddress = new Uri(builder.HostEnvironment.BaseAddress);


builder.Services.AddScoped(sp => new HttpClient { BaseAddress = baseAddress });

builder.Services.AddHttpClient<IDeviceClient, DeviceClient>(client => client.BaseAddress = new Uri(baseAddress, "api/devices/"));

builder.Services.AddBlazorBlueprintComponents();

await builder.Build().RunAsync();