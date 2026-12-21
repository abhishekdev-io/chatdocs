using System.Security.Cryptography;
using System.Text;
using Hangfire.Annotations;
using Hangfire.Dashboard;

namespace ChatDocs.Api.Infrastructure.BackgroundJob;

public class HangfireAuthFilter(string email, string password)
    : IDashboardAuthorizationFilter
{
    private readonly byte[] _expected =
        Encoding.UTF8.GetBytes("Basic " +
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{email}:{password}")));
            
    public bool Authorize([NotNull] DashboardContext context)
    {
        var http = context.GetHttpContext();
        var actual = Encoding.UTF8.GetBytes(http.Request.Headers.Authorization.ToString());

        if (CryptographicOperations.FixedTimeEquals(actual, _expected))
            return true;

        // Makes the browser show its login prompt.
        http.Response.Headers.WWWAuthenticate = "Basic realm=\"Hangfire\"";
        return false;
    }
}
