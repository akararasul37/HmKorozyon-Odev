using WebMarkupMin.AspNetCore8;
using WebMarkupMin.Core;

var contentRoot = Directory.GetCurrentDirectory();
var webRoot = Path.Combine(contentRoot, "wwwroot");

if (!Directory.Exists(webRoot))
{
    contentRoot = AppContext.BaseDirectory;
    webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot,
    WebRootPath = webRoot
});
// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();

// Add WebMarkupMin for HTML minification (obfuscation)
builder.Services.AddWebMarkupMin(options =>
{
    options.AllowMinificationInDevelopmentEnvironment = true;
    options.AllowCompressionInDevelopmentEnvironment = true;
})
.AddHtmlMinification(options =>
{
    options.MinificationSettings.RemoveHtmlComments = true;
    options.MinificationSettings.RemoveHtmlCommentsFromScriptsAndStyles = true;
    options.MinificationSettings.WhitespaceMinificationMode = WhitespaceMinificationMode.Aggressive;
    options.MinificationSettings.RemoveRedundantAttributes = true;
    options.MinificationSettings.MinifyInlineCssCode = true;
    options.MinificationSettings.MinifyInlineJsCode = true;
})
.AddHttpCompression();

// Add Authentication
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.Cookie.Name = "HmKorozyon.Admin";
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
    });

builder.Services.AddSignalR();
builder.Services.AddSingleton<HmKorozyon.Helpers.SpamDatabaseService>();

var app = builder.Build();

// Uygulama başlarken Spam SQLite veritabanını hazırla
app.Services.GetRequiredService<HmKorozyon.Helpers.SpamDatabaseService>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseWebMarkupMin(); // Enable HTML minification (obfuscation) middleware

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.MapHub<HmKorozyon.Hubs.MessageHub>("/messageHub");

app.Run();
