using HotelGuestAgenticSupportPlatform.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<DemoApiOptions>(builder.Configuration.GetSection(DemoApiOptions.SectionName));
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
