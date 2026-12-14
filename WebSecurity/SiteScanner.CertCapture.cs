using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace XUI.WebSecurity;

public static partial class SiteScanner
{
    private sealed class CertCapture
    {
        public X509Certificate2? Certificate;
        public SslPolicyErrors Errors;
        public bool Captured;
    }
}
