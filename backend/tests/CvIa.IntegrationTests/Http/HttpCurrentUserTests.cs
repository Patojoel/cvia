using System.Security.Claims;

using CvIa.Api.Shared;

using Microsoft.AspNetCore.Http;

namespace CvIa.IntegrationTests.Http;

public sealed class HttpCurrentUserTests
{
    [Fact]
    public void Reads_the_user_id_from_the_sub_claim()
    {
        var id = Guid.CreateVersion7();

        var user = UserWith(new Claim("sub", id.ToString()));

        Assert.Equal(id, user.UserId);
    }

    [Fact]
    public void Fails_when_the_sub_claim_is_missing()
    {
        var user = UserWith(new Claim("name", "Awa"));

        Assert.Throws<InvalidOperationException>(() => user.UserId);
    }

    [Fact]
    public void Fails_when_the_sub_claim_is_not_a_guid()
    {
        var user = UserWith(new Claim("sub", "pas-un-guid"));

        Assert.Throws<InvalidOperationException>(() => user.UserId);
    }

    private static HttpCurrentUser UserWith(params Claim[] claims)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };
        return new HttpCurrentUser(new HttpContextAccessor { HttpContext = context });
    }
}