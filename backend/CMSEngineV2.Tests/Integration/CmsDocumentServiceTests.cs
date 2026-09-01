using CMSEngineV2.Tests.TestSupport;
using CommonServices.DataHandling;
using LogicLayes.CmsBuilder;
using LogicLayes.NodeCatalog;
using ModelEntities.CmsBuilder;
using System;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using static CMSEngineV2.Tests.TestSupport.Nodes;

namespace CMSEngineV2.Tests.Integration
{
    // Runs against the same SQL Server database the application uses. Every test owns a
    // page it creates itself and hard-deletes afterwards, so no existing content is read
    // for mutation or written to.
    [Collection("database")]
    public class CmsDocumentServiceTests : IDisposable
    {
        private const string TestMarker = "zz-audit-test-";

        private readonly DatabaseFixture db;
        private readonly ICmsDocumentService service = new CmsDocumentService();
        private readonly INodeTypeCatalog catalog = Design.Catalog();

        public CmsDocumentServiceTests(DatabaseFixture db)
        {
            this.db = db;
            RemoveTestPages();
        }

        public void Dispose() => RemoveTestPages();

        private void RemoveTestPages()
            => db.Execute($"DELETE FROM CmsPage WHERE Slug LIKE '{TestMarker}%'");

        private Guid NewPage(string documentJson = null, int status = CmsPageStatus.Draft,
            string pageType = "Generic")
        {
            var id = Guid.NewGuid();
            db.Execute(
                @"INSERT INTO CmsPage (PageID, Title, Slug, Status, PageType, IsActive, IsDeleted, AddedOn, DocumentJson)
                  VALUES (@id, @title, @slug, @status, @type, 1, 0, GETDATE(), @doc)",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@title", "Audit test page");
                    cmd.Parameters.AddWithValue("@slug", TestMarker + id.ToString("N"));
                    cmd.Parameters.AddWithValue("@status", status);
                    cmd.Parameters.AddWithValue("@type", pageType);
                    cmd.Parameters.AddWithValue("@doc",
                        (object)documentJson ?? DBNull.Value);
                });
            return id;
        }

        private static CmsDocument RichDocument()
        {
            var bound = Row("row-1", Column("col-1",
                    Image("{{Image}}", "img-1"),
                    Heading("{{Title}}", "hd-1", "h5")))
                .Bind("Reviews", 4, sortBy: "OrderNo", sortDescending: true)
                .WithStyle("columns", "4");

            var hero = Section("sec-1",
                Container("con-1", Heading("Hello", "hd-0", "h1"), Text("Body", "txt-1")));
            hero.Style["variant"] = "hero";
            hero.HideOn("mobile");

            return Document(hero, Section("sec-2", bound));
        }

        [Fact]
        public async Task A_page_with_no_document_returns_null_rather_than_an_empty_one()
        {
            var id = NewPage(documentJson: null);
            Assert.Null(await service.GetDocumentAsync(id));
        }

        [Fact]
        public async Task An_unknown_page_id_yields_no_content_rather_than_throwing()
        {
            Assert.Null(await service.GetDocumentAsync(Guid.NewGuid()));

            // GetOrBuild falls through to the section migration, which for a page that
            // does not exist has nothing to migrate - so it answers "empty page", not null.
            var built = await service.GetOrBuildDocumentAsync(Guid.NewGuid());
            Assert.NotNull(built);
            Assert.Empty(built.Root);
        }

        [Fact]
        public async Task Saving_against_an_unknown_page_id_is_a_silent_no_op()
        {
            await service.SaveDocumentAsync(Guid.NewGuid(), RichDocument());
        }

        [Fact]
        public async Task Save_then_reload_returns_an_identical_structure()
        {
            var id = NewPage();
            var original = RichDocument();

            await service.SaveDocumentAsync(id, original);
            var reloaded = await service.GetDocumentAsync(id);

            Assert.Equal(new AppJson().Serialize(original), new AppJson().Serialize(reloaded));
        }

        [Fact]
        public async Task Load_edit_save_reload_keeps_every_edit_and_loses_nothing_else()
        {
            var id = NewPage();
            await service.SaveDocumentAsync(id, RichDocument());

            var loaded = await service.GetDocumentAsync(id);
            loaded.Root[0].Children[0].Children[0].Props["text"] = "Edited heading";
            loaded.Root[0].Children[0].Children.Add(Heading("Appended", "hd-new", "h3"));
            loaded.Root.Add(Section("sec-3", Container("con-3")));
            await service.SaveDocumentAsync(id, loaded);

            var reloaded = await service.GetDocumentAsync(id);

            Assert.Equal(3, reloaded.Root.Count);
            Assert.Equal("Edited heading", reloaded.Root[0].Children[0].Children[0].Props["text"]);
            Assert.Equal("Appended", reloaded.Root[0].Children[0].Children[2].Props["text"]);

            // Everything untouched survived the round trip.
            Assert.Equal("hero", reloaded.Root[0].Style["variant"]);
            Assert.True(reloaded.Root[0].Responsive["mobile"].Hidden);
            var row = reloaded.Root[1].Children[0];
            Assert.Equal("Reviews", row.DataBinding.SourceType);
            Assert.Equal(4, row.DataBinding.ItemCount);
            Assert.Equal("OrderNo", row.DataBinding.SortBy);
            Assert.True(row.DataBinding.SortDescending);
            Assert.Equal("4", row.Style["columns"]);
            Assert.Equal("{{Image}}", row.Children[0].Children[0].Props["src"]);
            Assert.Empty(DocumentValidator.Validate(reloaded, catalog));
        }

        [Fact]
        public async Task What_lands_in_the_column_is_json_SQL_Server_itself_accepts()
        {
            var id = NewPage();
            await service.SaveDocumentAsync(id, RichDocument());

            var valid = db.Scalar<int>(
                "SELECT ISJSON(DocumentJson) FROM CmsPage WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", id));
            Assert.Equal(1, valid);

            var rootSections = db.Scalar<int>(
                @"SELECT COUNT(*) FROM CmsPage p CROSS APPLY OPENJSON(p.DocumentJson, '$.Root') r
                  WHERE p.PageID = @id AND JSON_VALUE(r.value, '$.Type') = 'Section'",
                c => c.Parameters.AddWithValue("@id", id));
            Assert.Equal(2, rootSections);
        }

        [Fact]
        public async Task Saving_a_null_document_stores_an_empty_one_rather_than_null()
        {
            var id = NewPage();
            await service.SaveDocumentAsync(id, null);

            var reloaded = await service.GetDocumentAsync(id);
            Assert.NotNull(reloaded);
            Assert.Empty(reloaded.Root);
        }

        [Fact]
        public async Task Malformed_stored_json_degrades_to_no_document_instead_of_throwing()
        {
            var id = NewPage(documentJson: "{ this is not valid json");
            Assert.Null(await service.GetDocumentAsync(id));
        }

        [Fact]
        public async Task EnsureDocument_creates_and_persists_an_empty_document_for_a_blank_page()
        {
            var id = NewPage(documentJson: null);

            var created = await service.EnsureDocumentAsync(id);

            Assert.NotNull(created);
            Assert.Empty(created.Root);
            Assert.Equal(1, db.Scalar<int>(
                "SELECT ISJSON(DocumentJson) FROM CmsPage WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", id)));
        }

        [Fact]
        public async Task EnsureDocument_never_overwrites_a_document_that_already_exists()
        {
            var id = NewPage();
            await service.SaveDocumentAsync(id, RichDocument());
            var before = db.Scalar<string>("SELECT DocumentJson FROM CmsPage WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", id));

            await service.EnsureDocumentAsync(id);

            var after = db.Scalar<string>("SELECT DocumentJson FROM CmsPage WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", id));
            Assert.Equal(before, after);
        }

        [Fact]
        public async Task Opening_a_page_in_the_builder_never_writes_to_the_retired_CmsSection_table()
        {
            // CmsSection is migration-input only. If anything ever starts writing it,
            // there are suddenly two stores again - which is what 2B.5 removed.
            var before = db.Rows("SELECT COUNT(*) c, COUNT(UpdatedOn) u, MAX(AddedOn) a FROM CmsSection")[0];

            var id = NewPage(documentJson: null);
            await service.EnsureDocumentAsync(id);
            await service.SaveDocumentAsync(id, RichDocument());
            await service.GetOrBuildDocumentAsync(id);

            var after = db.Rows("SELECT COUNT(*) c, COUNT(UpdatedOn) u, MAX(AddedOn) a FROM CmsSection")[0];
            Assert.Equal(before["c"], after["c"]);
            Assert.Equal(before["u"], after["u"]);
            Assert.Equal(before["a"], after["a"]);
        }

        [Fact]
        public async Task CountRootSections_counts_only_root_level_Section_nodes()
        {
            var baseline = await service.CountRootSectionsAsync();

            var id = NewPage();
            // Three roots, but plenty of nested nodes that must not be counted.
            await service.SaveDocumentAsync(id, Document(
                Section("a", Container("ac", Heading("x", "ah"))),
                Section("b", Row("br", Column("bc"))),
                Section("c")));

            Assert.Equal(baseline + 3, await service.CountRootSectionsAsync());
        }

        [Fact]
        public async Task CountRootSections_ignores_deleted_pages_and_malformed_documents()
        {
            var baseline = await service.CountRootSectionsAsync();

            var broken = NewPage(documentJson: "not json");
            var deleted = NewPage();
            await service.SaveDocumentAsync(deleted, Document(Section("a"), Section("b")));
            db.Execute("UPDATE CmsPage SET IsDeleted = 1 WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", deleted));

            Assert.Equal(baseline, await service.CountRootSectionsAsync());
        }

        [Fact]
        public async Task A_soft_deleted_page_is_invisible_to_the_document_service()
        {
            var id = NewPage();
            await service.SaveDocumentAsync(id, RichDocument());
            db.Execute("UPDATE CmsPage SET IsDeleted = 1 WHERE PageID = @id",
                c => c.Parameters.AddWithValue("@id", id));

            Assert.Null(await service.GetDocumentAsync(id));
        }

        [Fact]
        public async Task A_large_tree_saves_and_reloads_intact()
        {
            var id = NewPage();
            var doc = new CmsDocument();
            for (var s = 0; s < 25; s++)
            {
                var container = Container($"c{s}");
                for (var i = 0; i < 20; i++)
                {
                    container.Children.Add(Heading($"Heading {s}.{i}", $"h{s}-{i}"));
                }
                doc.Root.Add(Section($"s{s}", container));
            }

            await service.SaveDocumentAsync(id, doc);
            var reloaded = await service.GetDocumentAsync(id);

            Assert.Equal(25, reloaded.Root.Count);
            // 25 x (section + container + 20 headings)
            Assert.Equal(550, DocumentValidator.Flatten(reloaded).Count());
            Assert.Empty(DocumentValidator.Validate(reloaded, catalog));
        }
    }
}
