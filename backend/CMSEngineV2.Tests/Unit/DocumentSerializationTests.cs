using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using ModelEntities.CmsBuilder;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using static CMSEngineV2.Tests.TestSupport.Nodes;

namespace CMSEngineV2.Tests.Unit
{
    // The document crosses three serializers on a normal edit:
    //   server -> browser  : System.Text.Json with CamelCase   (Builder.cshtml)
    //   browser -> server  : MVC model binding, JsonSerializerDefaults.Web
    //   server -> database : AppJson.Serialize, default (Pascal) naming
    // A mismatch anywhere silently drops data, so all three legs are covered here.
    public class DocumentSerializationTests
    {
        private static readonly JsonSerializerOptions ToBrowser =
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        // What [FromBody] uses inside MVC.
        private static readonly JsonSerializerOptions FromBrowser =
            new JsonSerializerOptions(JsonSerializerDefaults.Web);

        private static CmsDocument SampleDocument()
        {
            var bound = Row("row-1", Column("col-1",
                    Image("{{Image}}", "img-1"),
                    Heading("{{Title}}", "hd-1", "h5")))
                .Bind("Reviews", 4, sortBy: "OrderNo", sortDescending: true)
                .WithStyle("columns", "4")
                .WithStyle("gap", "24px");

            var section = Section("sec-1",
                Container("con-1", Heading("Hello", "hd-0", "h1"), Text("Body", "txt-1")),
                bound);
            section.Style["variant"] = "hero";
            section.HideOn("mobile");

            return Document(section);
        }

        private static void AssertSameShape(CmsDocument expected, CmsDocument actual)
        {
            Assert.NotNull(actual);
            Assert.Equal(expected.SchemaVersion, actual.SchemaVersion);

            var a = DocumentValidator.Flatten(expected).ToList();
            var b = DocumentValidator.Flatten(actual).ToList();
            Assert.Equal(a.Count, b.Count);

            for (var i = 0; i < a.Count; i++)
            {
                Assert.Equal(a[i].Id, b[i].Id);
                Assert.Equal(a[i].Type, b[i].Type);
                Assert.Equal(a[i].Props, b[i].Props);
                Assert.Equal(a[i].Style, b[i].Style);
                Assert.Equal(a[i].Responsive.Keys.OrderBy(k => k), b[i].Responsive.Keys.OrderBy(k => k));
                foreach (var key in a[i].Responsive.Keys)
                {
                    Assert.Equal(a[i].Responsive[key].Hidden, b[i].Responsive[key].Hidden);
                }
                Assert.Equal(a[i].DataBinding?.SourceType, b[i].DataBinding?.SourceType);
                Assert.Equal(a[i].DataBinding?.ItemCount, b[i].DataBinding?.ItemCount);
                Assert.Equal(a[i].DataBinding?.Repeat, b[i].DataBinding?.Repeat);
                Assert.Equal(a[i].DataBinding?.SortBy, b[i].DataBinding?.SortBy);
                Assert.Equal(a[i].DataBinding?.SortDescending, b[i].DataBinding?.SortDescending);
                Assert.Equal(a[i].Children.Count, b[i].Children.Count);
            }
        }

        [Fact]
        public async Task AppJson_round_trip_preserves_the_whole_tree()
        {
            var original = SampleDocument();

            var json = new AppJson().Serialize(original);
            var restored = await new AppJson().Deserialize<CmsDocument>(json);

            AssertSameShape(original, restored);
        }

        [Fact]
        public async Task Full_builder_round_trip_preserves_the_whole_tree()
        {
            // server -> browser -> server -> database -> server
            var original = SampleDocument();

            var toBrowser = JsonSerializer.Serialize(original, ToBrowser);
            var posted = JsonSerializer.Deserialize<CmsDocument>(toBrowser, FromBrowser);
            var stored = new AppJson().Serialize(posted);
            var reloaded = await new AppJson().Deserialize<CmsDocument>(stored);

            AssertSameShape(original, reloaded);
        }

        [Fact]
        public void The_stored_form_uses_the_property_names_the_dashboard_query_expects()
        {
            // CmsDocumentService.CountRootSectionsAsync reads $.Root and $.Type via
            // OPENJSON, so a naming-policy change here would silently zero that figure.
            var json = new AppJson().Serialize(SampleDocument());

            using var doc = JsonDocument.Parse(json);
            Assert.True(doc.RootElement.TryGetProperty("Root", out var root));
            Assert.Equal("Section", root[0].GetProperty("Type").GetString());
            Assert.True(root[0].TryGetProperty("Children", out _));
            Assert.True(root[0].TryGetProperty("Props", out _));
            Assert.True(root[0].TryGetProperty("Style", out _));
        }

        [Theory]
        [InlineData("{ this is not json")]
        [InlineData("not json at all")]
        [InlineData("{\"Root\": [ }")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Malformed_stored_json_deserialises_to_null_instead_of_throwing(string bad)
        {
            var result = await new AppJson().Deserialize<CmsDocument>(bad);
            Assert.Null(result);
        }

        [Fact]
        public async Task A_document_whose_json_is_valid_but_structurally_wrong_does_not_throw()
        {
            // Right shape, wrong types inside - the kind of thing a hand-edit produces.
            var result = await new AppJson().Deserialize<CmsDocument>("{\"SchemaVersion\":1,\"Root\":null}");
            Assert.NotNull(result);
            Assert.Null(result.Root);
        }

        [Fact]
        public async Task An_unknown_node_type_survives_a_round_trip_untouched()
        {
            // Forward compatibility: an older build must not silently drop a node type
            // it does not recognise when the user saves.
            var doc = Document(Section("s1", Node("FutureWidget", "fw-1")));

            var restored = await new AppJson().Deserialize<CmsDocument>(new AppJson().Serialize(doc));

            Assert.Equal("FutureWidget", restored.Root[0].Children[0].Type);
        }

        [Fact]
        public async Task Empty_collections_round_trip_without_becoming_null()
        {
            var restored = await new AppJson().Deserialize<CmsDocument>(
                new AppJson().Serialize(Document(Section("s1"))));

            Assert.NotNull(restored.Root[0].Children);
            Assert.Empty(restored.Root[0].Children);
            Assert.NotNull(restored.Root[0].Props);
            Assert.NotNull(restored.Root[0].Style);
            Assert.NotNull(restored.Root[0].Responsive);
            Assert.Null(restored.Root[0].DataBinding);
        }

        [Fact]
        public void An_empty_document_serialises_to_a_shape_the_renderer_accepts()
        {
            var json = new AppJson().Serialize(new CmsDocument());
            using var doc = JsonDocument.Parse(json);
            Assert.Equal(1, doc.RootElement.GetProperty("SchemaVersion").GetInt32());
            Assert.Equal(0, doc.RootElement.GetProperty("Root").GetArrayLength());
        }
    }
}
