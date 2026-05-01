using LMS.Admin;
using LMS.Admin.Configs;
using LMS.Admin.Settings;
using LMS.Application.Settings;
using LMS.Domain.Exceptions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var section = builder.Configuration.GetSection(nameof(ApplicationSettings));
builder.Services.Configure<ApplicationSettings>(section);
var settings = section.Get<ApplicationSettings>();

if (string.IsNullOrWhiteSpace(settings?.ApiBaseAddress))
    throw new MissingSettingException(nameof(ApplicationSettings.ApiBaseAddress));

builder.Services.Configure<AuthSettings>(builder.Configuration.GetSection("Auth"));
builder.Services.Configure<FileUploadSettings>(builder.Configuration.GetSection("FileUpload"));

builder.Services.AddAuthorizationCore();

builder.Services.AddAppServices();
builder.Services.AddApiClients(builder.Configuration);

await builder.Build().RunAsync();