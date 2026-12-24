using System.Net;
using System.Net.Sockets;

namespace Zapateria.Utilities.Helpers
{
    // Sorğu hədləri üçün müştəri açarı
    public static class ClientIp
    {
        public static string Key(HttpContext context)
        {
            IPAddress? ip = context.Connection.RemoteIpAddress;
            if (ip is null) return "unknown";
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (ip.AddressFamily != AddressFamily.InterNetworkV6) return ip.ToString();
            // IPv6-da bir müştəri bütöv /64 blokuna sahibdir: ünvanı dəyişib həddi keçə bilməsin
            byte[] bytes = ip.GetAddressBytes();
            Array.Clear(bytes, 8, 8);
            return new IPAddress(bytes) + "/64";
        }
    }
}
