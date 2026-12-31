using System.Net;
using System.Threading.RateLimiting;
using FluentValidation;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        public void AddDependencyInjectionRegistration(IConfiguration configuration, IHostEnvironment environment)
        {
            services.RegisterConfigurations(configuration, environment);
            services.AddUserContext();
            services.RegisterLimiters();
            services.RegisterServices();
            services.RegisterTools();
            services.RegisterDatabaseRepositories();
            services.RegisterIntegrationRepositories();
            services.RegisterValidators();
            services.RegisterMappings();
            services.RegisterHostedServices();
        }

        public void RegisterTools()
        {
            services.TryAddScoped<IDocumentSearchTool, DocumentSearchTool>();
            services.TryAddScoped<IArticleSearchTool, ArticleSearchTool>();
            services.TryAddScoped<IArticleStatisticsTool, ArticleStatisticsTool>();
            services.TryAddScoped<IEmailTool, EmailTool>();
        }

        private void RegisterConfigurations(IConfiguration configuration, IHostEnvironment environment)
        {
            services.AddConfiguration<IArmyArticleImportOptions, ArmyArticleImportOptions>(configuration);
            services.AddConfiguration<IPoliceArticleImportOptions, PoliceArticleImportOptions>(configuration);
            services.AddConfiguration<IFirefightersArticleImportOptions, FirefightersArticleImportOptions>(configuration);
            services.AddConfiguration<IArticleImportOptions, ArticleImportOptions>(configuration);
            services.AddConfiguration<IOpenAiOptions, OpenAiOptions>(configuration);
            services.AddConfiguration<IChatOptions, ChatOptions>(configuration);
            services.AddConfiguration<IAiLimitOptions, AiLimitOptions>(configuration);
            services.AddConfiguration<IEmailOptions, EmailOptions>(configuration, validateConfiguration: emailOptions => ValidateEmailOptions(emailOptions, environment));
            services.AddConfiguration<IOpenSearchOptions, OpenSearchOptions>(configuration);
            services.AddConfiguration<IOpenTelemetryOptions, OpenTelemetryOptions>(configuration);
            services.AddConfiguration<IArticleEmbeddingOptions, ArticleEmbeddingOptions>(configuration);
            services.AddConfiguration<IAuthOptions, AuthOptions>(configuration);
            services.AddConfiguration<IMicrosoftAuthOptions, MicrosoftAuthOptions>(configuration);
            services.AddConfiguration<IGitHubAuthOptions, GitHubAuthOptions>(configuration);
            services.AddConfiguration<IFacebookAuthOptions, FacebookAuthOptions>(configuration);
        }

        private void AddUserContext()
        {
            services.AddHttpContextAccessor();
            services.TryAddScoped<IUserContext, UserContext>();
            services.TryAddScoped<IHttpUserContext>(provider => provider.GetRequiredService<IUserContext>());
        }

        private void RegisterLimiters()
        {
            services.TryAddSingleton<IAiLimitCounterService, AiLimitCounterService>();

            services.TryAddSingleton<PartitionedRateLimiter<Guid>>(_ => PartitionedRateLimiter.Create<Guid, Guid>(
                conversationId => RateLimitPartition.GetConcurrencyLimiter(conversationId, _ => new ConcurrencyLimiterOptions
                {
                    PermitLimit = 1,
                    QueueLimit = 0,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                })));

            services.TryAddSingleton<PartitionedRateLimiter<int>>(_ => PartitionedRateLimiter.Create<int, int>(userId =>
                RateLimitPartition.GetFixedWindowLimiter(userId, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 1,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0
                })));
        }

        private void RegisterServices()
        {
            services.TryAddScoped<ISmtpClient, SmtpClient>();
            services.TryAddScoped<IImapClient, ImapClient>();

            services.TryAddScoped<IAuthService, AuthService>();
            services.TryAddScoped<IAuthExternalService, AuthExternalService>();
            services.TryAddScoped<IAuthRegistrationService, AuthRegistrationService>();
            services.TryAddScoped<IEmailService, EmailService>();
            services.TryAddScoped<IWebSessionService, WebSessionService>();
            services.TryAddScoped<IArticleService, ArticleService>();
            services.TryAddScoped<IMainArticleService, MainArticleService>();
            services.TryAddScoped<IChatService, ChatService>();
            services.TryAddScoped<IAiLimitService, AiLimitService>();
            services.TryAddScoped<IChatMessageService, ChatMessageService>();
            services.TryAddScoped<IDocumentService, DocumentService>();
            services.TryAddScoped<ILogService, LogService>();
            services.TryAddScoped<IUserService, UserService>();
            services.TryAddScoped<IArticleEmbeddingService, ArticleEmbeddingService>();
            services.TryAddScoped<IArmyArticleImportService, ArmyArticleImportService>();
            services.TryAddScoped<IPoliceArticleImportService, PoliceArticleImportService>();
            services.TryAddScoped<IFirefightersArticleImportService, FirefightersArticleImportService>();
            services.TryAddScoped<ITokenService, TokenService>();
            services.TryAddScoped<ISearchEmbeddingService, SearchEmbeddingService>();
        }

        private void RegisterDatabaseRepositories()
        {
            services.TryAddScoped<IUserRepository, UserRepository>();
            services.TryAddScoped<IArticleRepository, ArticleRepository>();
            services.TryAddScoped<IMainArticleRepository, MainArticleRepository>();
            services.TryAddScoped<IChatConversationRepository, ChatConversationRepository>();
            services.TryAddScoped<IChatMessageRepository, ChatMessageRepository>();
            services.TryAddScoped<IChatAgentSessionRepository, ChatAgentSessionRepository>();
            services.TryAddScoped<IWebSessionRepository, WebSessionRepository>();
            services.TryAddScoped<ILogRepository, LogRepository>();
            services.TryAddScoped<IUnitOfWork>(provider => new UnitOfWork(provider.GetRequiredService<PublicSafetyHubDbContext>()));
        }

        private void RegisterIntegrationRepositories()
        {
            services.TryAddScoped<IDocumentSearchRepository, DocumentSearchRepository>();
            services.TryAddScoped<IArmyArticlesRepository, ArmyArticlesRepository>();
            services.TryAddScoped<IPoliceArticlesRepository, PoliceArticlesRepository>();
            services.TryAddScoped<IFirefightersArticlesRepository, FirefightersArticlesRepository>();
            services.TryAddScoped<IEmailRepository, EmailRepository>();
            services.TryAddScoped<IFileRepository, FileRepository>();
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
            services.AddHostedService<MainArticleJob>();
        }
    }

    private static void ValidateEmailOptions(IEmailOptions emailOptions, IHostEnvironment environment)
    {
        var smtp = emailOptions.Smtp;

        if (smtp is null || !smtp.Enabled || !smtp.DisableTls)
        {
            return;
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("EmailOptions:Smtp:DisableTls is allowed only in Development.");
        }

        if (smtp.UseSsl)
        {
            throw new InvalidOperationException("EmailOptions:Smtp:DisableTls cannot be combined with UseSsl.");
        }

        if (!IsLoopbackHost(smtp.Host))
        {
            throw new InvalidOperationException("EmailOptions:Smtp:DisableTls is allowed only for loopback hosts (localhost, 127.0.0.1, ::1).");
        }
    }

    private static bool IsLoopbackHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out var ipAddress) && IPAddress.IsLoopback(ipAddress));
    }
}
