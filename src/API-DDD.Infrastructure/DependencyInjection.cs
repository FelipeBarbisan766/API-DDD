using API_DDD.Application.Services.Auth;
using API_DDD.Application.Services.Images;
using API_DDD.Application.Services.Notifications;
using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;
using API_DDD.Infrastructure.Events;
using API_DDD.Infrastructure.Images;
using API_DDD.Infrastructure.Mailing;
using API_DDD.Infrastructure.Persistence;
using API_DDD.Infrastructure.Persistence.Repositories;
using API_DDD.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace API_DDD.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        return services
            .AddPersistence(configuration)
            .AddSecurity(configuration)
            .AddMailing(configuration)
            .AddImages(environment)
            .AddDomainEvents();
    }

    private static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();

        return services;
    }

    private static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IVerificationCodeGenerator, VerificationCodeGenerator>();

        services.AddOptions<GoogleAuthOptions>()
            .Bind(configuration.GetSection(GoogleAuthOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId), "Google ClientId is required.")
            .ValidateOnStart();
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();

        services
            .AddHttpClient<IGooglePictureDownloader, GooglePictureDownloader>(client =>
                client.Timeout = TimeSpan.FromSeconds(5))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false // a redirect could escape the host check
            });

        services.AddHttpContextAccessor();
        services.AddScoped<ICookieAuthService, CookieAuthService>();
        services.Configure<PersonalDataProtectionOptions>(configuration.GetSection(PersonalDataProtectionOptions.SectionName));
        services.AddSingleton<ICpfProtector, AesGcmCpfProtector>();
        services.AddSingleton(TimeProvider.System);
        
        return services;
    }

    private static IServiceCollection AddMailing(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Host)
                           && !string.IsNullOrWhiteSpace(options.Username)
                           && !string.IsNullOrWhiteSpace(options.Password)
                           && !string.IsNullOrWhiteSpace(options.SenderAddress),
                "Email Host, Username, Password and SenderAddress are required.")
            .ValidateOnStart();
        services.AddSingleton<IEmailSender, MailKitEmailSender>();

        return services;
    }

    private static IServiceCollection AddImages(this IServiceCollection services, IHostEnvironment environment)
    {
        services.Configure<LocalImageStorageOptions>(options =>
            options.RootPath = Path.Combine(environment.ContentRootPath, "wwwroot", "uploads"));

        services.AddSingleton<IProfileImageUrlResolver, PublicProfileImageUrlResolver>();
        services.AddSingleton<IProfileImageProcessor, SkiaProfileImageProcessor>();
        services.AddSingleton<IProfileImageStorage, LocalImageStorage>();

        return services;
    }

    private static IServiceCollection AddDomainEvents(this IServiceCollection services)
    {
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        return services;
    }
}