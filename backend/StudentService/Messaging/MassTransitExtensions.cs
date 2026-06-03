using MassTransit;
using StudentService.Consumers;

namespace StudentService.Messaging;

public static class MassTransitExtensions
{
    public static IServiceCollection AddStudentMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StudentEnrolledSyncConsumer>();
            x.AddConsumer<StudentUnenrolledSyncConsumer>();
            x.AddConsumer<ClassUpdatedSyncConsumer>();
            x.AddConsumer<ClassDeletedSyncConsumer>();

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
