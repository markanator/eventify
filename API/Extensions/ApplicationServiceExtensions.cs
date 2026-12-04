using Application.Core;
using Application.Interfaces;
using Infrastructure.Email;
using Infrastructure.Photos;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Persistence;

namespace API.Extensions
{
    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services,
        IConfiguration config)
        {
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Activities API", Version = "v1" });
            });

            services.AddDbContext<DataContext>(opt =>
            {
                var connectionString = config.GetConnectionString("DefaultConnection");
                opt.UseNpgsql(connectionString, opt =>
                {
                    // enable splitting of queries to improve perf, & prevent redundant data fetching
                    opt.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                });
            });
            services.AddCors(opt =>
            {
                opt.AddPolicy("CorsPolicy", policy =>
                            {
                                policy
                                    .AllowAnyMethod()
                                    .AllowAnyHeader()
                                    .AllowCredentials()
                                    .WithExposedHeaders("Pagination", "WWW-Authenticate")
                                    .WithOrigins(config["FE_CONNECTION_URL"]);
                            });
            });
            // to allow for CQRS + mediator pattern
            // the default singleton lifetime cannot depend on the scoped DataContext
            services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Transient);
            // allows for use of autoMapper throughout the project
            services.AddAutoMapper(cfg => { }, typeof(MappingProfiles).Assembly);
            // Dep Inj
            // add ability to get user from httpContext from any authenticated reqs
            services.AddScoped<IUserAccessor, UserAccessor>();
            services.AddScoped<IPhotoAccessor, PhotoAccessor>();
            services.AddScoped<IEmailSender, EmailSender>();
            // add cloud photo config
            services.Configure<CloudinarySettings>(config.GetSection("Cloudinary"));
            // adds signalR support
            services.AddSignalR();

            return services;
        }
    }
}
