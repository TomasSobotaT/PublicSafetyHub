using System.Text.Json;
using AutoMapper;
using PublicSafetyHub.Base.Filtering;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Specifications;
using PublicSafetyHub.Models.Articles;
using PublicSafetyHub.Models.Logging;
using PublicSafetyHub.Models.Users;
using PublicSafetyHub.Models.Documents;
using PublicSafetyHub.Models.Chat;
using PublicSafetyHub.Integration.IntegrationModels;

namespace PublicSafetyHub.Application.Automapper;

public class AutomapperProfile : Profile
{
    public AutomapperProfile()
    {
        MapArticle(this);
        MapUser(this);
        MapLog(this);
        MapDocument(this);
        MapChatMessage(this);
        CreateMap(typeof(PagedResult<>), typeof(PagedResult<>));
    }

    private static void MapArticle(IProfileExpression profile)
    {
        profile.CreateMap<ArticleEntity, Article>();
        profile.CreateMap<MainArticleEntity, MainArticle>()
            .ForMember(destination => destination.Headline,
                options => options.MapFrom(source => string.IsNullOrWhiteSpace(source.Headline) ? source.Article.Title : source.Headline))
            .ForMember(destination => destination.OriginUrl,
                options => options.MapFrom(source => source.Article.OriginUrl))
            .ForMember(destination => destination.Type,
                options => options.MapFrom(source => source.Article.Type))
            .ForMember(destination => destination.PublishedAt,
                options => options.MapFrom(source => source.Article.PublishedAt ?? source.Article.CreatedAt));
        profile.CreateMap<ArticleFilter, ArticleSpecification>()
            .ForMember(destination => destination.Type,
                options => options.PreCondition(source => !string.IsNullOrWhiteSpace(source.Type)))
            .ForMember(destination => destination.SearchMode,
                options => options.PreCondition(source => !string.IsNullOrWhiteSpace(source.SearchMode)))
            .ForMember(destination => destination.QueryEmbedding, options => options.Ignore());
    }

    private static void MapUser(IProfileExpression profile)
    {
        profile.CreateMap<UserEntity, User>();
        profile.CreateMap<UserFilter, UserSpecification>();
    }

    private static void MapLog(IProfileExpression profile)
    {
        profile.CreateMap<LogEntity, Log>()
            .ForMember(destination => destination.HasException,
                options => options.MapFrom(source => !string.IsNullOrWhiteSpace(source.Exception)));
        profile.CreateMap<LogFilter, LogSpecification>();
    }

    private static void MapDocument(IProfileExpression profile)
    {
        profile.CreateMap<Document, SearchDocument>()
            .ForMember(destination => destination.Embedding, options => options.Ignore())
            .ReverseMap();
    }

    private static void MapChatMessage(IProfileExpression profile)
    {
        profile.CreateMap<ChatMessageFilter, ChatMessageSpecification>()
            .ForMember(destination => destination.ConversationId, options => options.Ignore())
            .ForMember(destination => destination.UserId, options => options.Ignore())
            .ForMember(destination => destination.AnonymousOwnerId, options => options.Ignore());

        profile.CreateMap<ChatMessageEntity, ChatMessage>()
            .ForMember(destination => destination.Sources, options => options.MapFrom(source => DeserializeChatSources(source.SourcesJson)));
    }

    private static IReadOnlyList<ChatSource> DeserializeChatSources(string sourcesJson)
    {
        return string.IsNullOrWhiteSpace(sourcesJson)
            ? []
            : JsonSerializer.Deserialize<List<ChatSource>>(sourcesJson, JsonSerializerOptions.Web) ?? [];
    }
}
