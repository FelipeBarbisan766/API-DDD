using API_DDD.Application.EventHandlers;
using API_DDD.Application.Services.Auth;
using API_DDD.Application.Services.Images;
using API_DDD.Application.Services.Users;
using API_DDD.Domain.Aggregates.Events;
using API_DDD.Domain.SeedWork;
using Microsoft.Extensions.DependencyInjection;

namespace API_DDD.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserAuthenticator>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<VerifyCodeHandler>();
        services.AddScoped<SignUpHandler>();
        services.AddScoped<GoogleLoginHandler>();
        services.AddScoped<GoogleProfilePictureImporter>();

        services.AddScoped<ProfileImageUpdater>();
        services.AddScoped<UploadProfileImageHandler>();
        services.AddScoped<GetMeHandler>();
        services.AddScoped<IDomainEventHandler<VerificationCodeIssuedEvent>, SendVerificationCodeEmailHandler>();
        services.AddScoped<UpdatePersonalDataHandler>();
        
        return services;
    }
}