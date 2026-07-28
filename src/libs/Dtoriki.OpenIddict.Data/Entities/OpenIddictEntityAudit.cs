namespace Dtoriki.OpenIddict.Data.Entities;

/*
 * Имена таблиц и общих колонок вынесены в константы: они используются и в Fluent-конфигурациях,
 * и в документации схемы, а расхождение между ними обнаруживается только на этапе миграции.
 */
internal static class OpenIddictSchemaNames
{
    internal const string APPLICATIONS_TABLE = "openiddict_applications";
    internal const string AUTHORIZATIONS_TABLE = "openiddict_authorizations";
    internal const string SCOPES_TABLE = "openiddict_scopes";
    internal const string TOKENS_TABLE = "openiddict_tokens";
}
