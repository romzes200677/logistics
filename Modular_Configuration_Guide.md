# Гайд по созданию отдельных конфигураций для модулей

## Обзор

В модульной архитектуре важно иметь независимые конфигурации для каждого модуля. Это обеспечивает:
- Автономность модулей
- Легкое тестирование
- Независимое развертывание в будущем
- Четкое разделение настроек

## Стратегии конфигурации модулей

### 1. Конфигурация на основе Options Pattern (Рекомендуемый)

#### Структура конфигурационных классов

```csharp
// Common/Modules.Common.Configuration/ModuleConfigurationBase.cs
namespace Modules.Common.Configuration;

public abstract class ModuleConfigurationBase
{
    public string ModuleName { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public LogLevel LogLevel { get; set; } = LogLevel.Information;
}

// Users/Modules.Users.Configuration/UsersModuleConfiguration.cs
namespace Modules.Users.Configuration;

public class UsersModuleConfiguration : ModuleConfigurationBase
{
    public const string SectionName = "UsersModule";
    
    public override string ModuleName { get; set; } = "Users";
    
    // JWT настройки
    public JwtSettings Jwt { get; set; } = new();
    
    // Настройки паролей
    public PasswordSettings Password { get; set; } = new();
    
    // Настройки email
    public EmailSettings Email { get; set; } = new();
}

public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
    public int RefreshExpirationDays { get; set; } = 7;
}

public class PasswordSettings
{
    public int RequiredLength { get; set; } = 8;
    public bool RequireDigit { get; set; } = true;
    public bool RequireLowercase { get; set; } = true;
    public bool RequireUppercase { get; set; } = true;
    public bool RequireNonAlphanumeric { get; set; } = true;
}

public class EmailSettings
{
    public string SmtpServer { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
}
```

#### Конфигурация для других модулей

```csharp
// Shipments/Modules.Shipments.Configuration/ShipmentsModuleConfiguration.cs
namespace Modules.Shipments.Configuration;

public class ShipmentsModuleConfiguration : ModuleConfigurationBase
{
    public const string SectionName = "ShipmentsModule";
    
    public override string ModuleName { get; set; } = "Shipments";
    
    // Настройки жизненного цикла отправки
    public ShipmentLifecycleSettings Lifecycle { get; set; } = new();
    
    // Настройки интеграции
    public IntegrationSettings Integration { get; set; } = new();
    
    // Настройки уведомлений
    public NotificationSettings Notifications { get; set; } = new();
}

public class ShipmentLifecycleSettings
{
    public int MaxProcessingTimeHours { get; set; } = 24;
    public int MaxTransitTimeDays { get; set; } = 30;
    public bool AutoCancelExpired { get; set; } = true;
}

public class IntegrationSettings
{
    public bool EnableCarrierIntegration { get; set; } = true;
    public bool EnableStockIntegration { get; set; } = true;
    public int RetryAttempts { get; set; } = 3;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
}

public class NotificationSettings
{
    public bool EnableEmailNotifications { get; set; } = true;
    public bool EnableSmsNotifications { get; set; } = false;
    public string[] NotificationEmails { get; set; } = Array.Empty<string>();
}
```

### 2. Файлы конфигурации

#### appsettings.json (основной)

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=5432;Database=modular_monolith;User Id=admin;Password=admin;"
  },
  "UsersModule": {
    "ModuleName": "Users",
    "Enabled": true,
    "LogLevel": "Information",
    "Jwt": {
      "Key": "your_super_secret_key_here_change_in_production",
      "Issuer": "ModularMonolith",
      "Audience": "ModularMonolith.Users",
      "ExpirationMinutes": 60,
      "RefreshExpirationDays": 7
    },
    "Password": {
      "RequiredLength": 8,
      "RequireDigit": true,
      "RequireLowercase": true,
      "RequireUppercase": true,
      "RequireNonAlphanumeric": false
    },
    "Email": {
      "SmtpServer": "smtp.gmail.com",
      "Port": 587,
      "Username": "your-email@gmail.com",
      "Password": "your-app-password",
      "UseSsl": true
    }
  },
  "ShipmentsModule": {
    "ModuleName": "Shipments",
    "Enabled": true,
    "LogLevel": "Information",
    "Lifecycle": {
      "MaxProcessingTimeHours": 24,
      "MaxTransitTimeDays": 30,
      "AutoCancelExpired": true
    },
    "Integration": {
      "EnableCarrierIntegration": true,
      "EnableStockIntegration": true,
      "RetryAttempts": 3,
      "RetryDelay": "00:00:05"
    },
    "Notifications": {
      "EnableEmailNotifications": true,
      "EnableSmsNotifications": false,
      "NotificationEmails": ["admin@company.com"]
    }
  },
  "StocksModule": {
    "ModuleName": "Stocks",
    "Enabled": true,
    "LogLevel": "Information",
    "LowStockThreshold": 10,
    "AutoReorderEnabled": false,
    "ReorderQuantity": 100
  },
  "CarriersModule": {
    "ModuleName": "Carriers",
    "Enabled": true,
    "LogLevel": "Information",
    "DefaultCarrierTimeoutMinutes": 30,
    "EnableExternalApiIntegration": true,
    "MaxConcurrentShipments": 100
  }
}
```

#### appsettings.Development.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Modules": "Information"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=5432;Database=modular_monolith_dev;User Id=dev;Password=dev123;"
  },
  "UsersModule": {
    "LogLevel": "Debug",
    "Jwt": {
      "ExpirationMinutes": 1440 // 24 часа для разработки
    }
  },
  "ShipmentsModule": {
    "LogLevel": "Debug",
    "Integration": {
      "RetryAttempts": 1 // Меньше попыток в разработке
    }
  }
}
```

#### appsettings.Production.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Error"
    }
  },
  "UsersModule": {
    "LogLevel": "Warning",
    "Jwt": {
      "ExpirationMinutes": 15 // Короткое время в production
    }
  },
  "ShipmentsModule": {
    "LogLevel": "Information",
    "Integration": {
      "RetryAttempts": 5 // Больше попыток в production
    }
  }
}
```

### 3. Регистрация конфигураций в Dependency Injection

#### Базовый класс регистрации

```csharp
// Common/Modules.Common.Configuration/ModuleConfigurationExtensions.cs
namespace Modules.Common.Configuration;

public static class ModuleConfigurationExtensions
{
    public static IServiceCollection AddModuleConfiguration<T>(
        this IServiceCollection services, 
        IConfiguration configuration) 
        where T : ModuleConfigurationBase
    {
        var sectionName = typeof(T).GetNestedType("SectionName")?.GetField("SectionName")?.GetValue(null) as string 
                          ?? typeof(T).Name.Replace("Configuration", "");
        
        services.Configure<T>(configuration.GetSection(sectionName));
        
        // Валидация конфигурации
        services.AddSingleton<IValidateOptions<T>, ModuleConfigurationValidator<T>>();
        
        // Регистрация самой конфигурации для доступа
        services.AddSingleton(provider => 
            provider.GetRequiredService<IOptions<T>>().Value);
        
        return services;
    }
    
    public static IServiceCollection AddModuleConfigurations(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Автоматическая регистрация всех конфигураций
        var configurationTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ModuleConfigurationBase)) && !t.IsAbstract)
            .ToList();
            
        foreach (var configType in configurationTypes)
        {
            var method = typeof(ModuleConfigurationExtensions)
                .GetMethod(nameof(AddModuleConfiguration))
                .MakeGenericMethod(configType);
                
            method.Invoke(null, new object[] { services, configuration });
        }
        
        return services;
    }
}

public class ModuleConfigurationValidator<T> : IValidateOptions<T> 
    where T : ModuleConfigurationBase
{
    public ValidateOptionsResult Validate(string name, T options)
    {
        var failures = new List<string>();
        
        if (string.IsNullOrWhiteSpace(options.ModuleName))
            failures.Add("ModuleName is required");
            
        // Дополнительная валидация для конкретных модулей
        ValidateModuleSpecific(options, failures);
        
        return failures.Any() 
            ? ValidateOptionsResult.Fail(failures) 
            : ValidateOptionsResult.Success;
    }
    
    protected virtual void ValidateModuleSpecific(T options, List<string> failures)
    {
        // Override в конкретных валидаторах
    }
}
```

#### Валидаторы для конкретных модулей

```csharp
// Users/Modules.Users.Configuration/UsersModuleConfigurationValidator.cs
namespace Modules.Users.Configuration;

public class UsersModuleConfigurationValidator : ModuleConfigurationValidator<UsersModuleConfiguration>
{
    protected override void ValidateModuleSpecific(UsersModuleConfiguration options, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(options.Jwt.Key))
            failures.Add("JWT Key is required");
            
        if (options.Jwt.ExpirationMinutes <= 0)
            failures.Add("JWT ExpirationMinutes must be positive");
            
        if (options.Password.RequiredLength < 6)
            failures.Add("Password RequiredLength must be at least 6");
    }
}
```

### 4. Регистрация в Program.cs

```csharp
// ModularMonolith.Host/Program.cs
using Modules.Common.Configuration;
using Modules.Users.Configuration;
using Modules.Shipments.Configuration;
using Modules.Stocks.Configuration;
using Modules.Carriers.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Регистрация всех конфигураций модулей
builder.Services.AddModuleConfigurations(builder.Configuration);

// Или ручная регистрация для большего контроля
builder.Services.AddModuleConfiguration<UsersModuleConfiguration>(builder.Configuration);
builder.Services.AddModuleConfiguration<ShipmentsModuleConfiguration>(builder.Configuration);
builder.Services.AddModuleConfiguration<StocksModuleConfiguration>(builder.Configuration);
builder.Services.AddModuleConfiguration<CarriersModuleConfiguration>(builder.Configuration);

// Регистрация модулей с их конфигурациями
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddShipmentsModule(builder.Configuration);
builder.Services.AddStocksModule(builder.Configuration);
builder.Services.AddCarriersModule(builder.Configuration);

var app = builder.Build();

// Проверка конфигураций при старте
using (var scope = app.Services.CreateScope())
{
    var usersConfig = scope.ServiceProvider.GetRequiredService<UsersModuleConfiguration>();
    var shipmentsConfig = scope.ServiceProvider.GetRequiredService<ShipmentsModuleConfiguration>();
    
    Console.WriteLine($"Users module enabled: {usersConfig.Enabled}");
    Console.WriteLine($"Shipments module enabled: {shipmentsConfig.Enabled}");
}

app.Run();
```

### 5. Использование конфигураций в модулях

#### Внедрение конфигурации в сервисы

```csharp
// Users/Modules.Users.Features/Users/RegisterUser/RegisterUserHandler.cs
namespace Modules.Users.Features.Users.RegisterUser;

public class RegisterUserHandler(
    UserManager<User> userManager,
    IOptions<UsersModuleConfiguration> config,
    ILogger<RegisterUserHandler> logger) : IRegisterUserHandler
{
    private readonly UsersModuleConfiguration _config = config.Value;
    
    public async Task<Result<UserResponse>> HandleAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        // Использование конфигурации
        logger.LogInformation("Registering user with password policy: {RequiredLength} chars", 
            _config.Password.RequiredLength);
            
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email,
            UserName = request.Email
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            logger.LogInformation("Failed to register user: {@Errors}", result.Errors);
            return UserErrors.RegistrationFailed(result.Errors);
        }

        // Отправка email если настроено
        if (_config.Email.Enabled)
        {
            await SendWelcomeEmailAsync(user.Email);
        }

        return new UserResponse(user.Id, user.Email);
    }
    
    private async Task SendWelcomeEmailAsync(string email)
    {
        // Использование настроек SMTP
        // ...
    }
}
```

#### Конфигурация с условной логикой

```csharp
// Shipments/Modules.Shipments.Features/Shipments/CreateShipment/CreateShipmentHandler.cs
public class CreateShipmentHandler(
    ShipmentsDbContext context,
    IOptions<ShipmentsModuleConfiguration> config,
    IEventPublisher eventPublisher,
    ILogger<CreateShipmentHandler> logger) : ICreateShipmentHandler
{
    private readonly ShipmentsModuleConfiguration _config = config.Value;
    
    public async Task<Result<ShipmentResponse>> HandleAsync(CreateShipmentRequest request, CancellationToken cancellationToken)
    {
        // Проверка включенности модуля
        if (!_config.Enabled)
        {
            return ShipmentErrors.ModuleDisabled();
        }
        
        // Проверка интеграционных настроек
        if (_config.Integration.EnableStockIntegration)
        {
            var stockResponse = await CheckStockAsync(request.Items, cancellationToken);
            if (!stockResponse.IsSuccess)
                return stockResponse.Errors;
        }
        
        var shipment = CreateShipment(request);
        
        // Уведомления если настроены
        if (_config.Notifications.EnableEmailNotifications)
        {
            await SendNotificationAsync(shipment);
        }
        
        return shipment.MapToResponse();
    }
}
```

### 6. Конфигурация для тестирования

#### Тестовые конфигурации

```csharp
// Tests/TestConfigurations/TestUsersModuleConfiguration.cs
namespace Tests.TestConfigurations;

public class TestUsersModuleConfiguration : UsersModuleConfiguration
{
    public TestUsersModuleConfiguration()
    {
        ModuleName = "Users-Test";
        LogLevel = LogLevel.Debug;
        Jwt = new JwtSettings
        {
            Key = "test_key_for_testing_only",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpirationMinutes = 5 // Короткое время для тестов
        };
        Password = new PasswordSettings
        {
            RequiredLength = 6 // Упрощенные требования для тестов
        };
        Email = new EmailSettings
        {
            Enabled = false // Отключаем email в тестах
        };
    }
}
```

#### Использование в тестах

```csharp
// Tests/Integration/UsersModuleTests.cs
public class UsersModuleTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory _factory;
    
    public UsersModuleTests(TestApplicationFactory factory)
    {
        _factory = factory;
    }
    
    [Fact]
    public async Task RegisterUser_WithValidData_ShouldSucceed()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new RegisterUserRequest
        {
            Email = "test@example.com",
            Password = "Test123!"
        };
        
        // Act
        var response = await client.PostAsJsonAsync("/api/users/register", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

// Tests/TestApplicationFactory.cs
public class TestApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Замена конфигурации на тестовую
            services.Configure<UsersModuleConfiguration>(new TestUsersModuleConfiguration());
            
            // Другие тестовые настройки
            services.RemoveAll(typeof(DbContextOptions<UsersDbContext>));
            services.AddDbContext<UsersDbContext>(options =>
                options.UseInMemoryDatabase("UsersTestDb"));
        });
    }
}
```

### 7. Динамическая конфигурация

#### Обновление конфигурации в runtime

```csharp
// Common/Modules.Common.Configuration/DynamicConfigurationService.cs
public interface IDynamicConfigurationService
{
    Task<T> GetConfigurationAsync<T>(string moduleName) where T : ModuleConfigurationBase;
    Task UpdateConfigurationAsync<T>(string moduleName, T configuration) where T : ModuleConfigurationBase;
    Task ReloadConfigurationAsync(string moduleName);
}

public class DynamicConfigurationService : IDynamicConfigurationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DynamicConfigurationService> _logger;
    
    public DynamicConfigurationService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<DynamicConfigurationService> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }
    
    public async Task<T> GetConfigurationAsync<T>(string moduleName) where T : ModuleConfigurationBase
    {
        using var scope = _serviceProvider.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<T>>();
        return options.Value;
    }
    
    public async Task UpdateConfigurationAsync<T>(string moduleName, T configuration) where T : ModuleConfigurationBase
    {
        // Обновление в базе данных или внешнем хранилище
        // ...
        
        // Перезагрузка конфигурации
        await ReloadConfigurationAsync(moduleName);
        
        _logger.LogInformation("Configuration updated for module: {ModuleName}", moduleName);
    }
    
    public async Task ReloadConfigurationAsync(string moduleName)
    {
        // Логика перезагрузки конфигурации
        // Можно использовать IOptionsSnapshot для обновления
    }
}
```

### 8. Мониторинг конфигураций

#### Health checks для конфигураций

```csharp
// Common/Modules.Common.Configuration/ConfigurationHealthCheck.cs
public class ConfigurationHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _serviceProvider;
    
    public ConfigurationHealthCheck(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();
        var issues = new List<string>();
        
        using var scope = _serviceProvider.CreateScope();
        
        // Проверка конфигурации каждого модуля
        var usersConfig = scope.ServiceProvider.GetService<IOptions<UsersModuleConfiguration>>();
        if (usersConfig?.Value != null)
        {
            data["UsersModule_Enabled"] = usersConfig.Value.Enabled;
            if (string.IsNullOrWhiteSpace(usersConfig.Value.Jwt.Key))
                issues.Add("UsersModule: JWT Key is not configured");
        }
        
        var shipmentsConfig = scope.ServiceProvider.GetService<IOptions<ShipmentsModuleConfiguration>>();
        if (shipmentsConfig?.Value != null)
        {
            data["ShipmentsModule_Enabled"] = shipmentsConfig.Value.Enabled;
            if (shipmentsConfig.Value.Integration.RetryAttempts <= 0)
                issues.Add("ShipmentsModule: Invalid retry attempts configuration");
        }
        
        return issues.Any() 
            ? HealthCheckResult.Degraded("Configuration issues detected", data: data)
            : HealthCheckResult.Healthy("All configurations are valid", data: data);
    }
}
```

## Заключение

Такой подход к конфигурации модулей обеспечивает:

- **Независимость** - каждый модуль имеет свои настройки
- **Тестируемость** - легкая подмена конфигураций в тестах
- **Гибкость** - поддержка разных окружений
- **Валидацию** - проверка конфигураций при старте
- **Мониторинг** - health checks для конфигураций
- **Динамическое обновление** - возможность изменения в runtime

Это создает прочную основу для модульной архитектуры с четким разделением ответственности.