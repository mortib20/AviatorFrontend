using Serilog;
using Serilog.Events;

namespace AviatorFrontend.Metrics;

public abstract class Program
{
    const string logFormat = "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}{Scope}] {Message:lj}{NewLine}{Exception}";
    
    public static void Main(string[] args)
    {
        var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
        if (!Directory.Exists(logPath))
        {
            Directory.CreateDirectory(logPath);
        }
        
        Log.Logger = new LoggerConfiguration()
            .Enrich.WithDemystifiedStackTraces()
            .WriteTo.Console(LogEventLevel.Information, outputTemplate: logFormat)
            .WriteTo.File(Path.Combine(logPath, "ServerLog.txt"), LogEventLevel.Debug)
            .CreateLogger();

        try
        {
            Log.Information("Start web application...");
            
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddSerilog();

            builder.Services.AddControllers();
            
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            app.MapControllers();
            
            app.UseSwagger();
            app.UseSwaggerUI(s =>
            {
                s.EnableFilter();
                s.EnableDeepLinking();
                s.EnableSwaggerDocumentUrlsEndpoint();
                s.EnableTryItOutByDefault();
                s.EnableValidator();
                
                s.DisplayOperationId();
                s.DisplayRequestDuration();
                
                s.ShowCommonExtensions();
                s.ShowExtensions();

                s.ExposeSwaggerDocumentUrlsRoute = true;
            });
            app.MapSwagger();
            
            app.MapGet("/", () => "Hello World!");

            app.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly...");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}