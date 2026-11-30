// Garde-fou d'origine du runtime de dev (Hosting/DevServer.Allowed) : boucle locale seule, et port libre
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class DevServerTests
{
    [Theory]
    [InlineData("localhost:5180", null, true)]
    [InlineData("localhost:5180", "http://localhost:5180", true)]
    [InlineData("127.0.0.1:5180", "http://127.0.0.1:5180", true)]
    [InlineData("evil.example", null, false)]
    [InlineData("localhost:5180", "https://evil.example", false)]
    [InlineData("localhost:5180", "http://localhost:3000", false)]
    [InlineData("localhost:5180", "http://localhost:5173", false)]
    [InlineData("localhost:5173", "http://localhost:5173", true, 5173)]
    public void LocalOnly(string host, string? origin, bool expected, int? frontPort = null)
    {
        var http = new DefaultHttpContext();
        http.Request.Host = new HostString(host);
        if (origin != null) http.Request.Headers.Origin = origin;
        Assert.Equal(expected, DevServer.Allowed(http, 5180, frontPort));
    }

    // Un port pris (autre instance) ne fait pas sortir le runtime : le suivant libre est pris
    [Fact]
    public void FreePortSkipsBusy()
    {
        var taken = new TcpListener(IPAddress.Loopback, 0);
        taken.Start();
        var busy = ((IPEndPoint)taken.LocalEndpoint).Port;
        try
        {
            var free = DevServer.FreePort(busy);
            Assert.True(free > busy);
            Assert.Equal(free, DevServer.FreePort(free));
        }
        finally { taken.Stop(); }
    }
}
