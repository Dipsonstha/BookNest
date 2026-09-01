# CMSEngineV2 automated tests

Regression suite for the CMS engine: the composition document, the node catalog, the
renderer, the content sources, the builder canvas, and the public/admin HTTP surface.

There are two runners because the engine has two halves. The server half is C#; the
builder's mutation logic (add / duplicate / delete / move / undo / redo / nesting rules)
lives only in `wwwroot/AdminSide/js/cms-builder-canvas.js`, so it is tested by loading
that exact file into a real DOM rather than by re-implementing it.

## C# suite (xunit)

```bash
dotnet test CMSEngineV2.Tests/CMSEngineV2.Tests.csproj
```

| Folder        | Needs                    | Covers |
| ------------- | ------------------------ | ------ |
| `Unit/`       | nothing                  | `NodeTypeCatalog`, `NodeRenderService`, document serialization across all three serializers, `CmsSectionToDocumentConverter` |
| `Integration/`| SQL Server               | `CmsDocumentService` round trips, structural validation of every document actually in the database, `PageRenderService`, every content-source provider, branding |
| `EndToEnd/`   | SQL Server + running app | public routes, the authorization boundary, the builder open → edit → save → reload → render round trip, every admin screen |

`Integration/` and `EndToEnd/` read the connection string from `CMSEngineV2/appsettings.json`,
so they always target the same database the application uses. They create the pages they
work on (slugs prefixed `zz-audit-test-`, `zz-e2e-`, `zz-style-`) and hard-delete them
afterwards; nothing else is written.

### End-to-end prerequisites

Start the application first:

```bash
dotnet run --project CMSEngineV2 --launch-profile https
```

then set the sign-in credentials:

```bash
CMS_TEST_USER=you@example.com CMS_TEST_PASSWORD=... dotnet test CMSEngineV2.Tests/CMSEngineV2.Tests.csproj
```

| Variable             | Default                   | Purpose |
| -------------------- | ------------------------- | ------- |
| `CMS_TEST_BASEURL`   | `https://localhost:7222`  | where the app is listening |
| `CMS_TEST_USER`      | *(required for admin tests)* | administrator email |
| `CMS_TEST_PASSWORD`  | *(required for admin tests)* | administrator password |

The end-to-end tests fail loudly rather than skipping when the app is not running, so a
green run always means they really executed.

## Builder canvas suite (node)

```bash
cd CMSEngineV2.Tests/js
npm install
npm test
```

Loads the shipped `cms-builder-canvas.js` into jsdom with the DOM shell
`Views/CmsBuilder/Builder.cshtml` provides, stubs `fetch`/`Sortable`/`confirm`/the preview
iframe, and drives the real UI: palette clicks, tree action buttons, settings inputs,
keyboard shortcuts, and Sortable's own `onEnd` callback. Assertions are made against the
documents the builder POSTs, so they test what would actually be persisted.

A physical drag gesture cannot be produced in jsdom; the drop is delivered through the
same `onEnd` payload SortableJS raises, which exercises everything downstream of the
gesture. The gesture itself is verified by hand in a browser.
