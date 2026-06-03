using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ClassService.Consumers;

namespace ClassService.Messaging;

public static class MassTransitExtensions
{
    public static IServiceCollection AddClassMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StudentClassChangedConsumer>();
            x.AddConsumer<StudentDeletedEnrollmentConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(
                    configuration["RabbitMQ:Host"] ?? "localhost",
                    configuration["RabbitMQ:VirtualHost"] ?? "/",
                    h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });
                cfg.ConfigureEndpoints(context);
            });
        });
        return services;
    }
}
