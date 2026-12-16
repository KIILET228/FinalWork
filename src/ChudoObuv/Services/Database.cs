using System.IO;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace ChudoObuv.Services;

public static class Database
{
    private static string? _connectionString;

    public static string ConnectionString => _connectionString ??= LoadConnectionString();

    private static string LoadConnectionString()
    {
        var environmentValue = Environment.GetEnvironmentVariable("CHUDO_OBUV_CONNECTION");
        if (!string.IsNullOrWhiteSpace(environmentValue))
        {
            return environmentValue;
        }

        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(settingsPath))
        {
            throw new InvalidOperationException(
                "Не найден файл настроек appsettings.json. Восстановите файл рядом с исполняемым файлом приложения.");
        }

        using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
        if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
            connectionStrings.TryGetProperty("ChudoObuv", out var connectionString) &&
            !string.IsNullOrWhiteSpace(connectionString.GetString()))
        {
            return connectionString.GetString()!;
        }

        throw new InvalidOperationException(
            "В файле appsettings.json не указана строка подключения ConnectionStrings:ChudoObuv.");
    }

    public static SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }
}
