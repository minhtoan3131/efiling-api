using EFiling.Api.Data;
using EFiling.Api.Entities;
using EFiling.Api.Middleware;
using EFiling.Api.OpenApi;
using EFiling.Api.Security;
using EFiling.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EFiling.Api.Payments;
using EFiling.Api.Signing;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
                       ?? throw new InvalidOperationException("Missing connection string 'Default'.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(connectionString));
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ApplicationStatusChanger>();
builder.Services.AddScoped<ApplicationNumberGenerator>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PublicLookupService>();
builder.Services.AddScoped<DecisionService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<BankWebhookProcessor>();
builder.Services.AddScoped<BankSimulatorService>();
builder.Services.AddJwtAuthentication(builder.Configuration);

// Thiếu hoặc sai cấu hình phí thì dừng ngay lúc khởi động.
builder.Services.AddOptions<PaymentOptions>()
    .Bind(builder.Configuration.GetSection(PaymentOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<BankOptions>()
    .Bind(builder.Configuration.GetSection(BankOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<SigningOptions>()
    .Bind(builder.Configuration.GetSection(SigningOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<SigningCertificateProvider>();
builder.Services.AddSingleton<IDigitalSigner, DigitalSigner>();
builder.Services.AddSingleton<DecisionPdfGenerator>();

const string DemoCorsPolicy = "DemoUi";

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHostedService<DevDataSeeder>();

    // Chỉ để trang demo (thư mục frontend-demo) chạy ở cổng khác trên máy này gọi được API.
    // Không bật ở môi trường khác; chỉ nhận origin từ localhost hoặc 127.0.0.1.
    builder.Services.AddCors(options => options.AddPolicy(DemoCorsPolicy, policy => policy
        .SetIsOriginAllowed(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
        .AllowAnyHeader()
        .AllowAnyMethod()));
}

builder.Services.AddControllers();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

// Phải chạy trước app.Run(): tài khoản mẫu được tạo lúc khởi động và cần bảng đã có.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// Nạp chứng thư ngay lúc khởi động để thiếu file thì dừng, không đợi tới lần cấp đơn đầu tiên.
app.Services.GetRequiredService<SigningCertificateProvider>();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "EFiling API v1"));
}

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseCors(DemoCorsPolicy);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}