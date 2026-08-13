using System.Text;

namespace EduAgent.PacEngine;

public class PacGenerator
{
    private readonly List<string> _blockedDomains = new();
    private readonly object _lock = new();
    private string _redirectTarget = "PROXY 127.0.0.1:49999";

    public void UpdateBlacklist(List<string> domains, string redirectTarget = "PROXY 127.0.0.1:49999")
    {
        lock (_lock)
        {
            _blockedDomains.Clear();
            _blockedDomains.AddRange(domains);
            _redirectTarget = redirectTarget;
        }
    }

    public void AddDomain(string domain)
    {
        lock (_lock)
        {
            if (!_blockedDomains.Contains(domain))
                _blockedDomains.Add(domain);
        }
    }

    public void RemoveDomain(string domain)
    {
        lock (_lock)
        {
            _blockedDomains.Remove(domain);
        }
    }

    public string GeneratePacScript()
    {
        lock (_lock)
        {
            var sb = new StringBuilder();
            sb.AppendLine("// EduAgent PAC Script - Auto Generated");
            sb.AppendLine($"// Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"// Blocked domains: {_blockedDomains.Count}");
            sb.AppendLine();
            sb.AppendLine("function FindProxyForURL(url, host) {");
            sb.AppendLine("    // Normalize host to lowercase");
            sb.AppendLine("    host = host.toLowerCase();");
            sb.AppendLine();

            if (_blockedDomains.Count > 0)
            {
                sb.AppendLine("    // Blocked domain rules");
                foreach (var domain in _blockedDomains)
                {
                    var cleanDomain = domain.ToLower().TrimStart('*', '.');
                    sb.AppendLine($"    if (dnsDomainIs(host, '.{cleanDomain}') || host === '{cleanDomain}') {{");
                    sb.AppendLine($"        return '{_redirectTarget}';");
                    sb.AppendLine("    }");
                }
            }

            sb.AppendLine();
            sb.AppendLine("    // Default: direct connection");
            sb.AppendLine("    return 'DIRECT';");
            sb.AppendLine("}");

            return sb.ToString();
        }
    }

    public List<string> GetBlockedDomains()
    {
        lock (_lock)
        {
            return new List<string>(_blockedDomains);
        }
    }
}
