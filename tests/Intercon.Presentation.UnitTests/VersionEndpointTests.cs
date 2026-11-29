using Intercon.Presentation.Extensions;

namespace Intercon.Presentation.UnitTests
{
    public class VersionEndpointTests
    {
        [Fact]
        public void Read_ReturnsCommitBuiltAtAndEnvironment()
        {
            var vars = new Dictionary<string, string?>
            {
                ["GIT_COMMIT"] = "abc1234",
                ["BUILT_AT"] = "2026-11-29T15:04:05Z",
            };

            var info = VersionEndpoint.Read("Production", k => vars.GetValueOrDefault(k));

            Assert.Equal(new VersionInfo("abc1234", "2026-11-29T15:04:05Z", "Production"), info);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not a date")]
        public void Read_UsesFallbacksForMissingOrInvalidValues(string? builtAt)
        {
            var info = VersionEndpoint.Read("Development", k => k == "BUILT_AT" ? builtAt : null);

            Assert.Equal("unknown", info.Commit);
            Assert.Null(info.BuiltAt);
        }
    }
}
