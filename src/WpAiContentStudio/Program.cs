using System;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data;
using WpAiContentStudio.Middleware;
using WpAiContentStudio.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddDataProtection()
    .PersistKeysToDbContext<AppDbContext>()
    .SetApplicationName("WpAiContentStudio")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(180));

builder.Services.AddScoped<ISiteEncryptionService, SiteEncryptionService>();
builder.Services.AddScoped<IWpClientFactory, WpClientFactory>();
builder.Services.AddScoped<IWpThemeService, WpThemeService>();
builder.Services.AddScoped<IThemePaletteService, ThemePaletteService>();
builder.Services.AddScoped<IWordPressPublishService, WordPressPublishService>();
builder.Services.AddScoped<IFileExtractionService, FileExtractionService>();
builder.Services.AddScoped<IPromptBuilderService, PromptBuilderService>();
builder.Services.AddScoped<IOpenAiGenerationService, OpenAiGenerationService>();
builder.Services.AddScoped<IWordPressPclService, WordPressPclService>();

builder.Services.Configure<WpAiContentStudio.Models.WordPressJwtOptions>(
    builder.Configuration.GetSection("WordPressJwt"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Sites}/{action=Index}/{id?}");

app.Run();
