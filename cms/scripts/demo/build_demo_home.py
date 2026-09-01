"""Builds the demo homepage as a CMS document and posts it through the builder's own
save endpoint.

Everything here is expressed in the engine's vocabulary - nodes, style keys the schema
declares, per-breakpoint overrides - so the page is proof of what the CMS can build
rather than a hand-written template sitting outside it. No node type, style key or CSS
is invented for this page.
"""
import json
import os
import ssl
import urllib.parse
import urllib.request
import uuid
import http.cookiejar

BASE = os.environ.get("CMS_BASE", "https://localhost:7222")
USER = os.environ["CMS_TEST_USER"]
PASSWORD = os.environ["CMS_TEST_PASSWORD"]
PAGE_ID = os.environ["CMS_PAGE_ID"]

ctx = ssl.create_default_context()
ctx.check_hostname = False
ctx.verify_mode = ssl.CERT_NONE
jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(
    urllib.request.HTTPSHandler(context=ctx),
    urllib.request.HTTPCookieProcessor(jar),
)

# ---------------------------------------------------------------- node helpers

def nid():
    return str(uuid.uuid4())


def node(type_, style=None, props=None, children=None, responsive=None, binding=None):
    n = {
        "id": nid(),
        "type": type_,
        "props": props or {},
        "style": style or {},
        "responsive": responsive or {},
        "children": children or [],
    }
    if binding:
        n["dataBinding"] = binding
    return n


def section(style=None, children=None, responsive=None):
    return node("Section", style, None, children, responsive)


def container(style=None, children=None, responsive=None):
    return node("Container", style, None, children, responsive)


def row(style=None, children=None, responsive=None, binding=None):
    return node("Row", style, None, children, responsive, binding)


def grid(style=None, children=None, responsive=None, binding=None):
    return node("Grid", style, None, children, responsive, binding)


def column(style=None, children=None, responsive=None):
    return node("Column", style, None, children, responsive)


def card(style=None, children=None, responsive=None):
    return node("Card", style, None, children, responsive)


def nav(style=None, children=None, responsive=None):
    return node("Nav", style, None, children, responsive)


def heading(text, level="h2", style=None, responsive=None):
    return node("Heading", style, {"text": text, "level": level}, None, responsive)


def text(body, style=None, responsive=None):
    return node("Text", style, {"text": body}, None, responsive)


def html(markup, style=None):
    return node("Html", style, {"html": markup})


def image(src, alt, style=None, responsive=None):
    return node("Image", style, {"src": src, "alt": alt}, None, responsive)


def button(label, href, style=None):
    return node("Button", style, {"text": label, "href": href})


def spacer(height):
    return node("Spacer", {"height": height})


def divider(style=None):
    return node("Divider", style)


MOBILE = "mobile"
TABLET = "tablet"

# ---------------------------------------------------------------- the page

# 1. Navigation -----------------------------------------------------------------
navbar = section(
    {"background": "background", "padding": "0", "position": "sticky", "top": "0",
     "zIndex": "50", "borderWidth": "0 0 1px", "borderColor": "border"},
    [nav({"width": "contained", "justify": "between", "alignItems": "center",
          "padding": "18px 24px", "gap": "24px"},
         [heading("Northwind Studio", "h5", {"fontFamily": "heading", "fontSize": "h5"}),
          container({"width": "full", "direction": "row", "gap": "28px",
                     "alignItems": "center", "justify": "end"},
                    [html('<a href="#work">Work</a>', {"color": "text"}),
                     html('<a href="#approach">Approach</a>', {"color": "text"}),
                     html('<a href="#voices">Voices</a>', {"color": "text"}),
                     button("Start a project", "#contact",
                            {"fontSize": "small", "padding": "10px 18px"})],
                    {MOBILE: {"style": {"gap": "14px", "justify": "start"}}})])],
)

# 2. Hero ------------------------------------------------------------------------
hero = section(
    {"background": "#0d1b34", "color": "#f4f7fc", "padding": "132px 24px",
     "backgroundImage": "/media/demo/panel-5.svg", "backgroundSize": "cover",
     "backgroundPosition": "center", "overlay": "#0d1b34", "overlayOpacity": "0.82",
     "minHeight": "72vh", "alignItems": "center"},
    [container({"align": "center", "gap": "28px", "maxWidth": "820px"},
               [html('<span style="letter-spacing:.14em;text-transform:uppercase;font-size:.78rem;opacity:.75">'
                     'Design and build studio</span>'),
                heading("We turn ambitious ideas into websites that hold up", "h1",
                        {"color": "#ffffff", "maxWidth": "16ch", "lineHeight": "1.05"},
                        {MOBILE: {"style": {"fontSizeCustom": "2.25rem", "maxWidth": "100%"}}}),
                text("Strategy, design and engineering under one roof. We ship fast, "
                     "measure honestly, and leave you with something you can run yourself.",
                     {"color": "#c8d6ec", "fontSizeCustom": "1.15rem", "maxWidth": "56ch",
                      "align": "center"}),
                container({"width": "full", "direction": "row", "gap": "14px",
                           "justify": "center"},
                          [button("See our work", "#work", {"padding": "14px 28px"}),
                           button("Talk to us", "#contact",
                                  {"background": "transparent", "color": "#ffffff",
                                   "borderWidth": "1px", "borderColor": "#5b7096",
                                   "padding": "14px 28px",
                                   "hoverBackground": "#16294a"})],
                          {MOBILE: {"style": {"direction": "column"}}})]),
     ],
)

# 3. Statistics ------------------------------------------------------------------
def stat(value, label):
    return column({"align": "center", "gap": "6px"},
                  [heading(value, "h2", {"color": "primary", "fontSize": "h2"}),
                   text(label, {"color": "muted", "fontSize": "small", "align": "center"})])


stats = section(
    {"background": "surface", "padding": "56px 24px",
     "borderWidth": "0 0 1px", "borderColor": "border"},
    [container(None,
               [row({"columns": "4", "gap": "32px"},
                    [stat("11 yrs", "Building for the web"),
                     stat("140+", "Projects delivered"),
                     stat("30 days", "Median time to launch"),
                     stat("96%", "Clients who come back")],
                    {TABLET: {"style": {"columns": "2"}},
                     MOBILE: {"style": {"columns": "2", "gap": "24px"}}})])],
)

# 4. Split image / text -----------------------------------------------------------
split = section(
    {"padding": "104px 24px"},
    [container(None,
               [row({"columns": "2", "gap": "64px", "alignItems": "center"},
                    [column({"order": "1", "gap": "20px"},
                            [image("/media/demo/panel-1.svg", "Abstract decorative panel",
                                   {"radius": "large", "shadow": "medium",
                                    "aspectRatio": "4 / 3", "objectFit": "cover",
                                    "imageWidth": "100%"})],
                            {MOBILE: {"style": {"order": "2"}}}),
                     column({"order": "2", "gap": "18px"},
                            [html('<span style="letter-spacing:.12em;text-transform:uppercase;'
                                  'font-size:.75rem">Approach</span>', {"color": "primary"}),
                             heading("A small team that stays close to the work", "h2"),
                             text("No account layers, no handover cliff. The people who "
                                  "design your site are the people who build it, and they "
                                  "stay on after launch.", {"color": "muted"}),
                             html("<ul>"
                                  "<li><strong>Research first</strong> - we start with your "
                                  "customers, not a template.</li>"
                                  "<li><strong>Design in the browser</strong> - you see real "
                                  "pages on real devices, early.</li>"
                                  "<li><strong>Built to hand over</strong> - every page stays "
                                  "editable by your team.</li></ul>"),
                             button("How we work", "#approach",
                                    {"background": "transparent", "color": "primary",
                                     "borderWidth": "1px", "borderColor": "primary",
                                     "hoverBackground": "surface"})],
                            {MOBILE: {"style": {"order": "1"}}})],
                    {TABLET: {"style": {"columns": "1", "gap": "40px"}},
                     MOBILE: {"style": {"columns": "1", "gap": "32px"}}})])],
)

# 5. Feature cards ----------------------------------------------------------------
FEATURES = [
    ("Strategy", "Positioning, messaging and an information architecture that reflects how "
                 "people actually decide."),
    ("Design", "A design system, not a set of screens - so the tenth page looks as considered "
               "as the first."),
    ("Engineering", "Accessible, fast, and boring in all the right places. No framework "
                    "churn for its own sake."),
    ("Content", "Structured content your team can edit without asking anyone for help."),
    ("Measurement", "Analytics wired to the questions you actually have about the business."),
    ("Care", "Support that keeps the site healthy long after the launch announcement."),
]

features = section(
    {"background": "surface", "padding": "104px 24px"},
    [container({"gap": "44px"},
               [container({"width": "full", "align": "center", "gap": "14px",
                           "maxWidth": "640px"},
                          [heading("What we do", "h2", {"align": "center"}),
                           text("Six disciplines, one team. Take the whole thing or the part "
                                "you are missing.",
                                {"color": "muted", "align": "center"})]),
                grid({"minItemWidth": "290px", "gap": "24px"},
                     [card({"background": "background", "radius": "large",
                            "borderColor": "border", "shadow": "soft",
                            "padding": "30px", "gap": "12px",
                            "hoverBackground": "#f8fafd"},
                           [heading(title, "h5"),
                            text(body, {"color": "muted", "fontSize": "small"})])
                      for title, body in FEATURES],
                     {MOBILE: {"style": {"minItemWidth": "100%"}}})])],
)

# 6. Testimonials - bound to the Reviews table -------------------------------------
voices = section(
    {"padding": "104px 24px"},
    [container({"gap": "44px"},
               [container({"width": "full", "align": "center", "gap": "14px",
                           "maxWidth": "640px"},
                          [heading("What clients say", "h2", {"align": "center"}),
                           text("Pulled live from the Reviews table - edit them under "
                                "Client Pages and this section follows.",
                                {"color": "muted", "align": "center", "fontSize": "small"})]),
                grid({"minItemWidth": "300px", "gap": "24px"},
                     [card({"background": "surface", "radius": "large",
                            "borderColor": "border", "padding": "30px", "gap": "14px"},
                           [html("{{Description}}", {"color": "text"}),
                            divider({"borderColor": "border"}),
                            heading("{{Title}}", "h6", {"color": "primary"})])],
                     {MOBILE: {"style": {"minItemWidth": "100%"}}},
                     binding={"sourceType": "Reviews", "repeat": True, "itemCount": 6,
                              "sortBy": "OrderNo", "sortDescending": False})])],
)

# 7. Gallery - bound to the Gallery table -------------------------------------------
gallery = section(
    {"background": "#0d1b34", "color": "#f4f7fc", "padding": "104px 24px"},
    [container({"gap": "40px"},
               [container({"width": "full", "align": "center", "gap": "12px",
                           "maxWidth": "620px"},
                          [heading("Selected work", "h2", {"color": "#ffffff",
                                                           "align": "center"}),
                           text("Bound to the Gallery table. Upload images under Client "
                                "Pages and they appear here.",
                                {"color": "#a9bdd9", "align": "center",
                                 "fontSize": "small"})]),
                grid({"minItemWidth": "260px", "gap": "20px"},
                     [column({"gap": "10px"},
                             [image("{{Image}}", "{{GalleryName}}",
                                    {"radius": "medium", "aspectRatio": "4 / 3",
                                     "objectFit": "cover", "imageWidth": "100%"}),
                              heading("{{GalleryName}}", "h6", {"color": "#dbe6f6"})])],
                     {MOBILE: {"style": {"minItemWidth": "100%"}}},
                     binding={"sourceType": "Gallery", "repeat": True, "itemCount": 6,
                              "sortBy": "DisplayOrder", "sortDescending": False})])],
)

# 8. Call to action -------------------------------------------------------------------
cta = section(
    {"padding": "96px 24px", "background": "surface"},
    [container(None,
               [card({"background": "primary", "color": "#ffffff", "radius": "large",
                      "padding": "64px 48px", "align": "center", "gap": "20px",
                      "shadow": "strong"},
                     [heading("Have something in mind?", "h2", {"color": "#ffffff",
                                                                "align": "center"}),
                      text("Tell us what you are trying to do. We will tell you honestly "
                           "whether we are the right people for it.",
                           {"color": "#dce8fb", "align": "center", "maxWidth": "52ch"}),
                      button("Start a conversation", "#contact",
                             {"background": "#ffffff", "color": "primary",
                              "padding": "14px 30px", "hoverBackground": "#eef4ff"})],
                     {MOBILE: {"style": {"padding": "40px 24px"}}})])],
)

# 9. Contact ---------------------------------------------------------------------------
contact = section(
    {"padding": "104px 24px"},
    [container({"gap": "40px"},
               [row({"columns": "2", "gap": "56px"},
                    [column({"gap": "16px"},
                            [heading("Get in touch", "h2"),
                             text("We reply to everything within two working days.",
                                  {"color": "muted"}),
                             html('<p><strong>Email</strong><br>hello@example.com</p>'
                                  '<p><strong>Phone</strong><br>+44 20 7946 0000</p>'
                                  '<p><strong>Studio</strong><br>Unit 4, Bevin Court<br>'
                                  'London, EC1</p>')]),
                     column({"gap": "16px"},
                            [image("/media/demo/panel-3.svg", "Abstract decorative panel",
                                   {"radius": "large", "aspectRatio": "16 / 9",
                                    "objectFit": "cover", "imageWidth": "100%"})])],
                    {TABLET: {"style": {"columns": "1", "gap": "36px"}},
                     MOBILE: {"style": {"columns": "1"}}})])],
)

# 10. Footer -----------------------------------------------------------------------------
footer = section(
    {"background": "#0a1425", "color": "#93a6c4", "padding": "64px 24px 40px"},
    [container({"gap": "32px"},
               [row({"columns": "4", "gap": "40px"},
                    [column({"gap": "10px"},
                            [heading("Northwind Studio", "h6", {"color": "#ffffff"}),
                             text("A design and build studio for teams who care how it works.",
                                  {"fontSize": "small", "color": "#8399ba"})]),
                     column({"gap": "8px"},
                            [heading("Studio", "h6", {"color": "#ffffff"}),
                             html('<p><a href="#approach">Approach</a><br>'
                                  '<a href="#work">Work</a><br>'
                                  '<a href="#voices">Voices</a></p>',
                                  {"fontSize": "small"})]),
                     column({"gap": "8px"},
                            [heading("Services", "h6", {"color": "#ffffff"}),
                             html('<p>Strategy<br>Design<br>Engineering<br>Content</p>',
                                  {"fontSize": "small"})]),
                     column({"gap": "8px"},
                            [heading("Contact", "h6", {"color": "#ffffff"}),
                             html('<p>hello@example.com<br>+44 20 7946 0000</p>',
                                  {"fontSize": "small"})])],
                    {TABLET: {"style": {"columns": "2"}},
                     MOBILE: {"style": {"columns": "1", "gap": "28px"}}}),
                divider({"borderColor": "#1e3355"}),
                text("© 2026 Northwind Studio. Built with the CMS.",
                     {"fontSize": "small", "color": "#6f83a3"})])],
)

SECTIONS = [navbar, hero, stats, split, features, voices, gallery, cta, contact, footer]

# A section that states its own padding is more specific than the stylesheet's mobile
# easing, so it has to carry its own phone value. Authored here through exactly the
# mechanism the device tabs use, rather than by special-casing anything in the engine.
MOBILE_PADDING = {
    1: "72px 20px",   # hero
    2: "40px 20px",   # stats
    3: "64px 20px",   # split
    4: "64px 20px",   # features
    5: "64px 20px",   # voices
    6: "64px 20px",   # gallery
    7: "56px 20px",   # cta
    8: "64px 20px",   # contact
    9: "48px 20px 32px",  # footer
}

for index, padding in MOBILE_PADDING.items():
    node_ = SECTIONS[index]
    node_["responsive"].setdefault(MOBILE, {"style": {}})
    node_["responsive"][MOBILE].setdefault("style", {})
    node_["responsive"][MOBILE]["style"]["padding"] = padding

DOCUMENT = {
    "schemaVersion": 1,
    "root": SECTIONS,
}

# ---------------------------------------------------------------- post it

def post(path, data, content_type=None):
    request = urllib.request.Request(BASE + path, data=data, method="POST")
    if content_type:
        request.add_header("Content-Type", content_type)
    return opener.open(request)


login = urllib.parse.urlencode(
    {"EmailID": USER, "Password": PASSWORD, "ReturnUrl": "/"}).encode()
post("/account/login", login, "application/x-www-form-urlencoded").read()

body = json.dumps(DOCUMENT).encode("utf-8")
response = post("/cmsbuilder/savedocument?pageId=" + PAGE_ID, body, "application/json")
print("save:", response.status)


def count(nodes):
    return sum(1 + count(n.get("children") or []) for n in nodes)


print("sections:", len(DOCUMENT["root"]), "| nodes:", count(DOCUMENT["root"]))
