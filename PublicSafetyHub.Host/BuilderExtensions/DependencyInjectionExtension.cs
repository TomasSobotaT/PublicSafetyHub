using FluentValidation;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PublicSafetyHub.AI.Agents;
using PublicSafetyHub.AI.Agents.Interfaces;
using PublicSafetyHub.AI.Tools.Interfaces;
using PublicSafetyHub.Application.Jobs;
using PublicSafetyHub.Application.Services;
using PublicSafetyHub.Application.Services.Interfaces;
using PublicSafetyHub.Application.Tools;
using PublicSafetyHub.Application.Validators;
using PublicSafetyHub.Application.UserContext;
using PublicSafetyHub.Base.OpenIddictAuth;
using PublicSafetyHub.Base.Extensions;
using PublicSafetyHub.Core.Configurations;
using PublicSafetyHub.Base.UserContext;
using PublicSafetyHub.Base.UnitOfWork;
using PublicSafetyHub.Data.Repositories;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;
using PublicSafetyHub.Integration.Repositories.Interfaces;
using PublicSafetyHub.Integration.Repositories;
using PublicSafetyHub.Application.Automapper;

namespace PublicSafetyHub.Host.BuilderExtensions;

public static class DependencyInjectionExtension
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDependencyInjectionRegistration(IConfiguration configuration)
        {
            services.RegisterConfigurations(configuration);
            services.RegisterServices();
            services.AddAI();
            services.RegisterRepositories();
            services.RegisterValidators();
            services.RegisterMappings();
            services.RegisterHostedServices();

            return services;
        }

        private void RegisterConfigurations(IConfiguration configuration)
        {
            services.AddConfiguration<IArmyArticleImportOptions, ArmyArticleImportOptions>(configuration);
            services.AddConfiguration<IPoliceArticleImportOptions, PoliceArticleImportOptions>(configuration);
            services.AddConfiguration<IFirefightersArticleImportOptions, FirefightersArticleImportOptions>(configuration);
            services.AddConfiguration<IArticleImportOptions, ArticleImportOptions>(configuration);
            services.AddConfiguration<IOpenAiOptions, OpenAiOptions>(configuration);
            services.AddConfiguration<IChatOptions, ChatOptions>(configuration);
            services.AddConfiguration<IEmailOptions, EmailOptions>(configuration);
            services.AddConfiguration<IOpenSearchOptions, OpenSearchOptions>(configuration);
            services.AddConfiguration<IArticleEmbeddingOptions, ArticleEmbeddingOptions>(configuration);
            services.AddConfiguration<IAuthOptions, AuthOptions>(configuration);
        }

        private void RegisterServices()
        {
            services.AddHttpContextAccessor();
            services.TryAddScoped<IUserContext, UserContext>();
            services.TryAddScoped<IHttpUserContext>(provider => provider.GetRequiredService<IUserContext>());

            services.TryAddScoped<ISmtpClient, SmtpClient>();
            services.TryAddScoped<IImapClient, ImapClient>();

            services.TryAddScoped<IAuthService, AuthService>();
            services.TryAddScoped<IArticleService, ArticleService>();
            services.TryAddScoped<IChatService, ChatService>();
            services.TryAddScoped<IDocumentService, DocumentService>();
            services.TryAddScoped<ILogService, LogService>();
            services.TryAddScoped<IUserService, UserService>();
            services.TryAddScoped<IArticleEmbeddingService, ArticleEmbeddingService>();
            services.TryAddScoped<IArmyArticleImportService, ArmyArticleImportService>();
            services.TryAddScoped<IPoliceArticleImportService, PoliceArticleImportService>();
            services.TryAddScoped<IFirefightersArticleImportService, FirefightersArticleImportService>();
            services.TryAddScoped<ITokenService, TokenService>();
        }

        public IServiceCollection AddAI()
        {
            services.TryAddScoped<IDocumentSearchTool, DocumentSearchTool>();
            services.TryAddScoped<IArticleSearchTool, ArticleSearchTool>();
            services.TryAddScoped<IEmailTool, EmailTool>();

            services.TryAddScoped<ISearchAgent, SearchAgent>();
            services.TryAddScoped<IInternalAgent, InternalAgent>();

            return services;
        }

        private void RegisterRepositories()
        {
            services.TryAddScoped<IUserRepository, UserRepository>();
            services.TryAddScoped<IArticleRepository, ArticleRepository>();
            services.TryAddScoped<IDocumentSearchRepository, DocumentSearchRepository>();
            services.TryAddScoped<ILogRepository, LogRepository>();
            services.TryAddScoped<IArmyArticlesRepository, ArmyArticlesRepository>();
            services.TryAddScoped<IPoliceArticlesRepository, PoliceArticlesRepository>();
            services.TryAddScoped<IFirefightersArticlesRepository, FirefightersArticlesRepository>();
            services.TryAddScoped<IEmailRepository, EmailRepository>();
            services.TryAddScoped<IUnitOfWork>(provider => new UnitOfWork(provider.GetRequiredService<PublicSafetyHubDbContext>()));
        }

        private void RegisterValidators()
        {
            services.AddValidatorsFromAssemblyContaining<RegisterUserRequestValidator>();
        }

        private void RegisterMappings()
        {
            services.AddAutoMapper(_ => { }, typeof(AutomapperProfile));
        }

        private void RegisterHostedServices()
        {
            services.AddHostedService<AuthClientInitializer>();
            services.AddHostedService<ArticleImportJob>();
            services.AddHostedService<ArticleEmbeddingJob>();
        }
    }
}
