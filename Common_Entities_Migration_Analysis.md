# Анализ сущностей Common для миграции в микросервисы

## Обзор архитектуры Common

Ваш Common проект состоит из 4 слоев:
- **Domain** - базовые сущности и паттерны
- **Application** - логика приложения и расширения
- **API** - HTTP абстракции и расширения
- **Infrastructure** - инфраструктурные реализации

## Категоризация сущностей

### 🟢 **БЛОКИ: Дублировать в каждом сервисе**
*Инфраструктурные паттерны, стабильные, без зависимостей*

### 🟡 **КОНТРАКТЫ: Вынести в Shared.Contracts**
*Интерфейсы для межсервисного взаимодействия*

### 🔴 **РЕФАКТОРИНГ: Пересмотреть архитектуру**
*Сложные зависимости, монолитные паттерны*

---

## 🟢 БЛОКИ (Дублировать в каждом сервисе)

### 1. **Results** - ✅ Уже обсудили
```csharp
// Дублировать: Result<T>, Error, ErrorType, IResult<T>
// Объем: ~200 строк
// Причина: Базовый строительный блок, как List<T>
```

### 2. **Handlers** - ✅ Дублировать
```csharp
// Дублировать: IHandler
// Объем: 1 строка
// Причина: Маркер интерфейс, базовый паттерн
public interface IHandler;
```

### 3. **Events** - ✅ Дублировать
```csharp
// Дублировать: IEvent, IEventHandler<T>, IEventPublisher
// Объем: ~20 строк
// Причина: Базовые паттерны Domain Events
public interface IEvent;
public interface IEventHandler<in TEvent> where TEvent : IEvent;
public interface IEventPublisher;
```

### 4. **AuditableEntity** - ✅ Дублировать
```csharp
// Дублировать: IAuditableEntity
// Объем: 8 строк
// Причина: Базовый интерфейс для аудита
public interface IAuditableEntity
{
    DateTime CreatedAtUtc { get; set; }
    DateTime? UpdatedAtUtc { get; set; }
}
```

---

## 🟡 КОНТРАКТЫ (Вынести в Shared.Contracts)

### 1. **Domain Events Messages**
```csharp
// Вынести в Shared.Contracts/Messages/
// Пример: ShipmentCreatedEvent, StockUpdatedEvent
// Причина: Межсервисное взаимодействие через события
public record ShipmentCreatedEvent(Guid ShipmentId, List<ShipmentItem> Items);
```

### 2. **Public API Contracts**
```csharp
// Вынести в Shared.Contracts/Contracts/
// Пример: CheckStockRequest, CreateCarrierRequest
// Причина: Контракты между сервисами
public record CheckStockRequest(List<ProductItem> Items);
```

### 3. **Common DTOs**
```csharp
// Вынести в Shared.Contracts/DTOs/
// Пример: ProductItem, Address, UserDto
// Причина: Общие модели данных между сервисами
public record ProductItem(string ProductName, int Quantity);
```

---

## 🔴 РЕФАКТОРИНГ (Пересмотреть архитектуру)

### 1. **EventPublisher** - ❌ Рефакторинг
```csharp
// ПРОБЛЕМА: Слишком сложный, монолитный
public class EventPublisher(IServiceProvider serviceProvider, ILogger<EventPublisher> logger)
    : IEventPublisher
{
    // 96 строк сложной логики
    // Зависит от IServiceProvider, логики DI
}

// РЕШЕНИЕ: Упростить или заменить на Message Broker
// Вариант 1: Простой publisher в каждом сервисе
public class SimpleEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent @event) where TEvent : IEvent
    {
        // Простая реализация без сложной логики
    }
}

// Вариант 2: Использовать Message Broker (RabbitMQ/Kafka)
// События уходят во внешнюю систему, а не обрабатываются внутри
```

### 2. **HandlerRegistrationExtensions** - ❌ Рефакторинг
```csharp
// ПРОБЛЕМА: Сложная рефлексия, монолитная регистрация
public static IServiceCollection RegisterHandlersFromAssemblyContaining(
    this IServiceCollection services, Type marker)
{
    // 70 строк сложной рефлексии
    // Сложная логика регистрации
}

// РЕШЕНИЕ: Упростить регистрацию
// Вариант 1: Явная регистрация
services.AddScoped<ICreateCarrierHandler, CreateCarrierHandler>();
services.AddScoped<IUpdateStockHandler, UpdateStockHandler>();

// Вариант 2: Простая конвенция
public static IServiceCollection RegisterHandlers(this IServiceCollection services)
{
    var assembly = Assembly.GetExecutingAssembly();
    // Простая регистрация по конвенции
}
```

### 3. **EndpointResultsExtensions** - ❌ Рефакторинг
```csharp
// ПРОБЛЕМА: Зависит от Result, связывает API с Domain
public static IResult ToProblem(this List<Error> errors)
{
    // Прямая зависимость от Error из Domain
}

// РЕШЕНИЕ: Разделить или дублировать
// Вариант 1: Дублировать в каждом сервисе
public static IResult ToProblem(this List<ServiceError> errors)
{
    // Использовать ServiceError из Shared.Contracts
}

// Вариант 2: Убрать и использовать стандартные методы
return Results.Problem("Error occurred");
```

### 4. **AuditableInterceptor** - ❌ Рефакторинг
```csharp
// ПРОБЛЕМА: EF Core специфичный, сложный
public class AuditableInterceptor : SaveChangesInterceptor
{
    // Зависит от EF Core, сложная логика
}

// РЕШЕНИЕ: Упростить или сделать специфичным для каждого сервиса
// Вариант 1: Простой interceptor в каждом сервисе
public class AuditableInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(...)
    {
        // Простая реализация
    }
}

// Вариант 2: Переход на Value Objects
public record AuditInfo(DateTime CreatedAtUtc, DateTime? UpdatedAtUtc = null);
```

### 5. **PolicyFactory** - ❌ Рефакторинг
```csharp
// ПРОБЛЕМА: Сложная система политик, монолитная
public interface IPolicyFactory
{
    string ModuleName { get; }
    Dictionary<string, Action<AuthorizationPolicyBuilder>> GetPolicies();
}

// РЕШЕНИЕ: Упростить авторизацию
// Вариант 1: Простые атрибуты
[Authorize(Policy = "CreateCarrier")]
public class CreateCarrierEndpoint { }

// Вариант 2: Специфичные политики для каждого сервиса
public static class CarrierPolicies
{
    public const string CreatePolicy = "Carrier.Create";
    public const string UpdatePolicy = "Carrier.Update";
}
```

---

## 📋 Пошаговый план миграции

### Этап 1: Подготовка (1 неделя)
1. **Создать Shared.Contracts проект**
2. **Вынести общие DTOs и Messages**
3. **Создать шаблоны для блоков**

### Этап 2: Дублирование блоков (1 неделя)
1. **Создать шаблоны для Result, Handlers, Events**
2. **Дублировать в существующих сервисах**
3. **Обновить namespace'ы**

### Этап 3: Рефакторинг сложных сущностей (2-3 недели)
1. **Упростить EventPublisher**
2. **Упростить HandlerRegistrationExtensions**
3. **Обновить EndpointResultsExtensions**
4. **Упростить AuditableInterceptor**

### Этап 4: Разделение на микросервисы (4-6 недель)
1. **Выделить первый сервис**
2. **Обновить зависимости**
3. **Настроить межсервисное взаимодействие**
4. **Повторить для других сервисов**

---

## 🎯 Рекомендации по приоритетам

### Высокий приоритет (сделать первым)
1. **Result, Handlers, Events** - базовые блоки
2. **Shared.Contracts** - общие контракты
3. **IAuditableEntity** - простой интерфейс

### Средний приоритет
1. **EventPublisher** - упростить реализацию
2. **HandlerRegistrationExtensions** - упростить регистрацию

### Низкий приоритет (можно отложить)
1. **EndpointResultsExtensions** - можно оставить как есть
2. **AuditableInterceptor** - работает, не трогать
3. **PolicyFactory** - работает, не трогать

---

## 💡 Альтернативные подходы

### 1. **Minimal Common**
```csharp
// Оставить только самое необходимое:
- Result<T>, Error, ErrorType
- IHandler, IEvent, IEventHandler<T>
- IAuditableEntity

// Все остальное - в конкретные сервисы
```

### 2. **Feature-based Common**
```csharp
// Разделить Common на функциональные пакеты:
- YourCompany.Common.Results (NuGet пакет)
- YourCompany.Common.Events (NuGet пакет)
- YourCompany.Common.Audit (NuGet пакет)
```

### 3. **Framework Approach**
```csharp
// Создать свой микро-фреймворк:
- YourCompany.Microservice.Framework
- Содержит базовые паттерны и шаблоны
- Используется как основа для всех сервисов
```

---

## 📊 Итоговая таблица

| Сущность | Действие | Приоритет | Сложность |
|----------|----------|-----------|-----------|
| Result<T>, Error | Дублировать | Высокий | Низкая |
| IHandler, IEvent | Дублировать | Высокий | Низкая |
| IAuditableEntity | Дублировать | Высокий | Низкая |
| Domain Events Messages | В Shared.Contracts | Высокий | Средняя |
| Public API Contracts | В Shared.Contracts | Высокий | Средняя |
| EventPublisher | Рефакторинг | Средний | Высокая |
| HandlerRegistrationExtensions | Рефакторинг | Средний | Средняя |
| EndpointResultsExtensions | Рефакторинг | Низкий | Средняя |
| AuditableInterceptor | Рефакторинг | Низкий | Средняя |
| PolicyFactory | Рефакторинг | Низкий | Высокая |

**Главный вывод**: Начните с дублирования базовых блоков (Result, Handlers, Events) и создания Shared.Contracts. Сложные сущности рефакторите по мере необходимости.