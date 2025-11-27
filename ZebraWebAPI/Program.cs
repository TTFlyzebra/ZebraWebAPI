using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using ZebraWebAPI.Data;
using ZebraWebAPI.Services;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// 配置数据库 - MySQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 21))));

// 配置JWT认证
var jwtKey = builder.Configuration["Jwt:Key"] ?? "YourSuperSecretKeyThatIsAtLeast32CharactersLong!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ZebraWebAPI";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ZebraWebAPI";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();

// 注册服务
builder.Services.AddScoped<IVerificationCodeService, VerificationCodeService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IUserService, UserService>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "Zebra Web API", 
        Version = "v1",
        Description = "基于手机号码的用户认证系统"
    });

    // 添加JWT认证到Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// 确保数据库和表已创建
try
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    var dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    
    if (string.IsNullOrEmpty(dbConnectionString))
    {
        logger.LogError("数据库连接字符串未配置");
        throw new InvalidOperationException("数据库连接字符串未配置");
    }

    // 首先确保数据库存在
    logger.LogInformation("正在检查数据库...");
    DatabaseInitializer.EnsureDatabaseExists(dbConnectionString, logger);

    // 然后确保表结构存在
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        logger.LogInformation("正在创建表结构...");
        context.Database.EnsureCreated();
        logger.LogInformation("数据库初始化完成");
    }
}
catch (MySqlConnector.MySqlException mysqlEx)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(mysqlEx, "数据库初始化失败 - MySQL 连接错误");
    logger.LogError("应用将继续运行，但数据库操作可能会失败。");
    logger.LogError("请检查 MySQL 服务器连接配置后重启应用。");
    // 不抛出异常，让应用继续运行，但会在日志中记录错误
    // 如果需要在数据库初始化失败时停止应用，可以取消下面的注释
    // throw;
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "数据库初始化失败");
    logger.LogError("应用将继续运行，但数据库操作可能会失败。");
    // 不抛出异常，让应用继续运行，但会在日志中记录错误
    // 如果需要在数据库初始化失败时停止应用，可以取消下面的注释
    // throw;
}

app.Run();
