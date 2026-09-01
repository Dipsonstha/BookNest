# Demo homepage

Rebuilds the sample homepage. Both scripts are reproducible and additive - nothing
here is part of the engine, and deleting the demo does not affect the CMS.

```bash
python scripts/demo/make_demo_assets.py

CMS_TEST_USER=you@example.com \
CMS_TEST_PASSWORD=... \
CMS_PAGE_ID=<the Home page's PageID> \
python scripts/demo/build_demo_home.py
```

`make_demo_assets.py` writes the abstract SVG panels the page uses into
`wwwroot/media/demo`. They are deliberately geometric: a generic builder should not
ship a previous client's photographs or imply an industry.

`build_demo_home.py` composes the page as a CMS document and posts it through the
builder's own save endpoint. Every section is expressed in the engine's vocabulary -
node types the catalog declares, style keys the schema declares, per-breakpoint
overrides the compiler renders. Nothing is special-cased for this page, which is the
point: it is evidence of what the CMS can build, not a template beside it.

`scripts/cms-demo-content.sql` seeds the six neutral Gallery rows the gallery section
binds to. Remove them with:

```sql
DELETE FROM dbo.Gallery WHERE GalleryName LIKE 'Sample project%';
```
