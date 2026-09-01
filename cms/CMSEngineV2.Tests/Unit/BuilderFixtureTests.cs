using CMSEngineV2.Tests.TestSupport;
using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    // The JS suite drives the real cms-builder-canvas.js, but it has to hand it a node
    // catalog, and JavaScript cannot read the C# one. That fixture is therefore generated
    // from the real catalog and committed; this test fails when the two diverge, and
    // rewrites the file so the fix is to re-run rather than to hand-edit JSON.
    public class BuilderFixtureTests
    {
        private const string FixtureName = "node-types.generated.json";

        // Matches how Builder.cshtml serialises the catalog for the browser.
        private static readonly JsonSerializerOptions Camel = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        };

        private static string FixturePath()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "CMSEngineV2.Tests", "js", FixtureName);
                if (Directory.Exists(Path.GetDirectoryName(candidate)))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Could not locate CMSEngineV2.Tests/js above " + AppContext.BaseDirectory);
        }

        [Fact]
        public void The_browser_test_fixture_matches_the_real_node_catalog()
        {
            var expected = JsonSerializer.Serialize(Design.Catalog().GetAll(), Camel)
                .Replace("\r\n", "\n");

            var path = FixturePath();
            var actual = File.Exists(path)
                ? File.ReadAllText(path).Replace("\r\n", "\n")
                : null;

            if (actual == expected)
            {
                return;
            }

            File.WriteAllText(path, expected);
            Assert.Fail(
                $"The builder's node-catalog fixture was out of date and has been regenerated at {path}. " +
                "Re-run the tests; if the JS suite now fails, the catalog change needs a matching " +
                "change in CMSEngineV2.Tests/js.");
        }

        [Fact]
        public void The_fixture_carries_what_the_settings_panel_needs_to_render_a_control()
        {
            var json = File.ReadAllText(FixturePath());
            using var document = JsonDocument.Parse(json);

            foreach (var type in document.RootElement.EnumerateArray())
            {
                Assert.True(type.TryGetProperty("type", out _));
                Assert.True(type.TryGetProperty("label", out _));
                Assert.True(type.TryGetProperty("isContainer", out _));

                foreach (var style in type.GetProperty("styleProps").EnumerateArray())
                {
                    // The panel addresses a field by name, places it by group, and decides
                    // which control to draw from editor. All three must survive the wire.
                    Assert.True(style.TryGetProperty("name", out var name));
                    Assert.False(string.IsNullOrWhiteSpace(name.GetString()));
                    Assert.True(style.TryGetProperty("group", out var group));
                    Assert.False(string.IsNullOrWhiteSpace(group.GetString()));
                    Assert.True(style.TryGetProperty("editor", out _));

                    // The CSS mapping must never cross into the browser.
                    Assert.False(style.TryGetProperty("declarations", out _));
                }
            }
        }
    }
}
