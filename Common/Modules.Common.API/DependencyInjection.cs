using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Modules.Common.API.ErrorHandling;
using Serilog;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

[SuppressMessage("Design", "MA0051:Method is too long")]
public static class DependencyInjection
{
    public static IServiceCollection AddCoreWebApiInfrastructure(this IServiceCollection services)
    {
        services
            .AddEndpointsApiExplorer()
            .AddSwaggerGen(options =>
            {
	            options.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });

	            // 📌 ИСПОЛЬЗУЙТЕ ApiKey вместо Http
	            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
	            {
		            Name = "Authorization",
		            Type = SecuritySchemeType.ApiKey,  // <- ВАЖНО: не Http
		            In = ParameterLocation.Header,
		            Description = "Введите только JWT токен без префикса 'Bearer'"
	            });

	            // Обновите SecurityRequirement с новым ID
	            options.AddSecurityRequirement(new OpenApiSecurityRequirement
	            {
		            {
			            new OpenApiSecurityScheme
			            {
				            Reference = new OpenApiReference
				            {
					            Type = ReferenceType.SecurityScheme,
					            Id = "Bearer"  // <- должно совпадать с Id из AddSecurityDefinition
				            }
			            },
			            []
		            }
	            });
            });

        services
            .AddExceptionHandler<GlobalExceptionHandler>()
            .AddProblemDetails();

        services.Configure<JsonOptions>(opt =>
        {
            opt.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        return services;
    }

    public static void AddCoreHostLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, loggerConfig) =>
            loggerConfig.ReadFrom.Configuration(context.Configuration));
    }
}
