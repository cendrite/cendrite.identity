using StackExchange.Redis;

namespace Identity.Infrastructure.Settings;

public sealed class ValkeySettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string? User { get; set; }
    public string? Password { get; set; }

    public ConfigurationOptions ToConfigurationOptions()
    {
        var options = new ConfigurationOptions
        {
            EndPoints = { { Host, Port } }
        };

        if (!string.IsNullOrEmpty(User))
        {
            options.User = User;
        }

        if (!string.IsNullOrEmpty(Password))
        {
            options.Password = Password;
        }

        return options;
    }
}
