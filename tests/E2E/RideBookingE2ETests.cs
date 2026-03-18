using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Xunit;

namespace E2E;

// Run against live stack: docker compose up
// Set env var E2E_BASE_URL=http://localhost:5000 before running
[Trait("Category", "E2E")]
public class RideBookingE2ETests
{
    private const string BaseUrl = "http://localhost:5000";
    private const string JwtKey = "rideshare-demo-super-secret-signing-key-32chars";

    private static string GenerateToken()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(expires: DateTime.UtcNow.AddHours(1), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task HappyPath_BookingConfirmed_EndToEnd()
    {
        var client = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GenerateToken());

        var response = await client.PostAsJsonAsync("/api/bookings", new
        {
            passengerId = Guid.NewGuid(),
            pickupLocation = "Airport Terminal 1",
            dropoffLocation = "City Centre Hotel"
        });

        Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<BookingAcceptedResponse>();
        Assert.NotEqual(Guid.Empty, body!.BookingId);

        // Poll for confirmation (saga is async)
        BookingStatusResponse? status = null;
        for (var i = 0; i < 10; i++)
        {
            await Task.Delay(500);
            var statusResponse = await client.GetAsync($"/api/bookings/{body.BookingId}");
            if (statusResponse.IsSuccessStatusCode)
            {
                status = await statusResponse.Content.ReadFromJsonAsync<BookingStatusResponse>();
                if (status?.Status is "Confirmed" or "Cancelled") break;
            }
        }

        Assert.Equal("Confirmed", status?.Status);
    }
}

record BookingAcceptedResponse(Guid BookingId);
record BookingStatusResponse(Guid BookingId, string Status, string? DriverName);
