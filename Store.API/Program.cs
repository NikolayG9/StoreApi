using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using Store.API.Extensions;
using Store.API.Middlewares;
using Store.Application.Extensions;
using Store.Application.Options;
using Store.Domain.Entities;
using Store.Infrastructure.Extensions;
using Store.Infrastructure.Seeders;
using System.Threading.RateLimiting;

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.AddPresentation();
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.Configure<GmailOptions>(builder.Configuration.GetSection(GmailOptions.GmailOptionsKey));
    builder.Services.Configure<BlobStorageOptions>(builder.Configuration.GetSection(BlobStorageOptions.BlobStorageOptionsKey));
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddFixedWindowLimiter("auth-and-api", limiter =>
        {
            limiter.PermitLimit = 30;
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            limiter.QueueLimit = 0;
        });
    });

    var app = builder.Build();

    var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IStoreSeeder>();

    await seeder.Seed();

    // Configure the HTTP request pipeline.
    app.UseMiddleware<ErrorHandlingMiddleware>();
    app.UseMiddleware<RequestTimeLoggingMiddleware>();

    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseCors(x => x
       .WithOrigins("https://elorienne-bridal.com", "https://www.elorienne-bridal.com")
       .AllowAnyHeader()
       .AllowAnyMethod()
       .AllowCredentials());

    app.UseHttpsRedirection();

    app.UseAuthorization();

    app.MapGroup("api/identity")
        .MapIdentityApi<User>()
        .RequireRateLimiting("auth-and-api");

    app.MapControllers()
        .RequireRateLimiting("auth-and-api");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application startup failed");
}
finally
{
    Log.CloseAndFlush();
}