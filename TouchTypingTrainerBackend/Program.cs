using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Text.Json;
using TouchTypingTrainerBackend.Data;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Repositories;
using TouchTypingTrainerBackend.Services;
using TouchTypingTrainerBackend.Services.OpenAI;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("TypingTutorialConnection");

// Add services to the container.
builder.Services.AddScoped<ISprocHelper, SprocHelper>(p =>
    new SprocHelper(connectionString));
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IUserResultRepository, UserResultRepository>();
builder.Services.AddScoped<IProgressRepository, ProgressRepository>();
builder.Services.AddScoped<ITestRepository, TestRepository>();
builder.Services.AddScoped<IAdaptiveExerciseRepository, AdaptiveExerciseRepository>();
builder.Services.AddScoped<IAdaptiveExerciseResultRepository, AdaptiveExerciseResultRepository>();
builder.Services.AddScoped<ISkillStatisticsRepository, SkillStatisticsRepository>();
builder.Services.AddScoped<ITypingTelemetryRepository, TypingTelemetryRepository>();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CalcService).Assembly));

builder.Services.AddTransient<ICalcService, CalcService>();
builder.Services.AddTransient<IErrorAnalyzer, ErrorAnalyzer>();
builder.Services.AddTransient<ISkillProfileBuilder, SkillProfileBuilder>();
builder.Services.AddTransient<IAdaptationEngine, AdaptationEngine>();
builder.Services.AddTransient<IBatchGenerationValidator, BatchGenerationValidator>();
builder.Services.AddOpenAIBatchGeneration(builder.Configuration);
builder.Services.Configure<AdaptiveGenerationOptions>(builder.Configuration.GetSection(AdaptiveGenerationOptions.SectionName));
builder.Services.AddScoped<IAdaptiveGenerationRepository, AdaptiveGenerationRepository>();
builder.Services.AddScoped<IAdaptiveBatchRepository, AdaptiveBatchRepository>();
builder.Services.AddScoped<IAdaptiveGenerationService, AdaptiveGenerationService>();
builder.Services.AddScoped<IRegularSkillProfileRebuilder, RegularSkillProfileRebuilder>();
//builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddScoped<ILayoutRepository, LayoutRepository>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder => builder.WithOrigins("http://localhost:3000")
                          .AllowAnyMethod()
                          .AllowAnyHeader());
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "Identity access token returned by /login?useCookies=false."
    });
    options.OperationFilter<AdaptiveSwaggerOperationFilter>();
    options.MapType<JsonElement>(() => new OpenApiSchema
    {
        OneOf = new List<OpenApiSchema>
        {
            new() { Type = "object", AdditionalPropertiesAllowed = true },
            new() { Type = "array", Items = new OpenApiSchema() }
        }
    });
});

builder.Services.AddDbContext<UserDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.Services.AddIdentityCore<IdentityUser>()
    .AddEntityFrameworkStores<UserDbContext>()
    .AddApiEndpoints();

builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

builder.Services.AddAuthorizationBuilder();

builder.Services.AddControllers();

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.UseCors("AllowAll");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapIdentityApi<IdentityUser>();

app.MapControllers();

app.UseAuthentication();

app.UseAuthorization();

app.Run();
