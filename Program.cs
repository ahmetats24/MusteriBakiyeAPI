using MusteriBakiyeAPI.Repositories;
using Oracle.ManagedDataAccess.Client;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { 
        Title = "Müşteri Bakiye API", 
        Version = "v1",
        Description = "Oracle veritabanı tabanlı müşteri borç bakiyesi analizi ve maksimum borç tespiti API'si. Bu API, seçilen bir müşterinin belirli bir dönemde hangi tarihte maksimum borç bakiyesine ulaştığını tespit eder ve borç seyrinin görselleştirilmesini sağlar.",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Müşteri Bakiye API Geliştirici",
            Email = "developer@musteribakiye.com"
        },
        License = new Microsoft.OpenApi.Models.OpenApiLicense
        {
            Name = "MIT License",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }
    });
    
    // XML dokümantasyonu ekle
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
    
    // API etiketleri
    c.TagActionsBy(api => new[] { "Müşteri Borç Analizi" });
    c.OrderActionsBy((apiDesc) => $"{apiDesc.ActionDescriptor.RouteValues["controller"]}_{apiDesc.HttpMethod}");
});

// Dependency Injection
builder.Services.AddScoped<MusteriRepository>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Oracle bağlantı ayarları
OracleConfiguration.TnsAdmin = null;
OracleConfiguration.WalletLocation = null;

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Müşteri Bakiye API v1");
        c.RoutePrefix = string.Empty; // Swagger UI'yi root'ta aç
        c.DocumentTitle = "Müşteri Bakiye API - Oracle Veritabanı";
    });
    
    // Development ortamında detaylı hata bilgileri
    app.UseDeveloperExceptionPage();
}
else
{
    // Production ortamında genel hata sayfası
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Middleware'ler
app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Request logging
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Request: {Method} {Path} from {RemoteIp}", 
        context.Request.Method, 
        context.Request.Path, 
        context.Connection.RemoteIpAddress);
    
    await next();
    
    logger.LogInformation("Response: {StatusCode} for {Method} {Path}", 
        context.Response.StatusCode, 
        context.Request.Method, 
        context.Request.Path);
});

app.UseAuthorization();
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => new { 
    status = "OK", 
    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
    environment = app.Environment.EnvironmentName,
    version = "1.0.0"
});

// API bilgi endpoint'i
app.MapGet("/api/info", () => new {
    name = "Müşteri Bakiye API",
    version = "1.0.0",
    description = "Oracle veritabanı tabanlı müşteri borç bakiyesi analizi API'si",
    database = "Oracle",
    endpoints = new[] {
        "GET /api/musteri - Müşteri listesi",
        "GET /api/musteri/{id}/maks-borc - Maksimum borç analizi",
        "GET /api/musteri/{id}/maks-borc-basit - Maksimum borç (basit format)",
        "GET /api/musteri/{id}/faturalar - Müşteri faturaları",
        "GET /api/musteri/{id}/borc-seyri - Borç seyri",
        "GET /api/musteri/{id}/ozet - Müşteri özet bilgileri",
        "GET /api/musteri/test-connection - Oracle bağlantı testi"
    },
    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
});

app.Run();