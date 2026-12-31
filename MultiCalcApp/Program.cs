using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MultiCalcApp;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddScoped<MultiCalcApp.Services.StandardCalculatorService>();
builder.Services.AddScoped<MultiCalcApp.Services.ProgrammerCalculatorService>();
builder.Services.AddScoped<MultiCalcApp.Services.TaxCalculatorService>();
builder.Services.AddScoped<MultiCalcApp.Services.UnitConverterService>();

await builder.Build().RunAsync();
