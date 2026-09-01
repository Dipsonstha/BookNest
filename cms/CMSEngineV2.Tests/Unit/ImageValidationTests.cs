using CMSEngineV2.Controllers;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace CMSEngineV2.Tests.Unit
{
    /// <summary>
    /// Upload validation (audit E-09).
    ///
    /// Uploads are written under wwwroot and served from the site's own origin, so what is
    /// accepted here decides whether an administrator can be attacked by opening the media
    /// library. Validation used to be the client-supplied extension alone, and the image
    /// allowlist contained svg.
    /// </summary>
    public sealed class ImageValidationTests
    {
        private static readonly byte[] PngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private static readonly byte[] JpegHeader = { 0xFF, 0xD8, 0xFF, 0xE0 };
        private static readonly byte[] GifHeader = { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 };
        private static readonly byte[] PdfHeader = { 0x25, 0x50, 0x44, 0x46, 0x2D };
        private static readonly byte[] ZipHeader = { 0x50, 0x4B, 0x03, 0x04 };

        private static IFormFile File(string name, byte[] header, int totalBytes = 512)
        {
            var content = new byte[Math.Max(totalBytes, header.Length)];
            Array.Copy(header, content, header.Length);
            var stream = new MemoryStream(content);
            return new FormFile(stream, 0, content.Length, "file", name)
            {
                Headers = new HeaderDictionary(),
            };
        }

        // ---- The headline issue -------------------------------------------------------

        [Fact]
        public void An_svg_is_refused_even_though_it_is_an_image_format()
        {
            var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");

            Assert.False(new ImageValidation().IsValidExtension(File("logo.svg", svg)));
        }

        [Fact]
        public void An_svg_disguised_as_a_png_is_refused_by_its_content()
        {
            // Renaming used to be enough, because only the extension was inspected.
            var svg = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>");

            Assert.False(new ImageValidation().IsValidExtension(File("logo.png", svg)));
        }

        // ---- Content must match the declared extension --------------------------------

        [Fact]
        public void An_html_payload_renamed_as_an_image_is_refused()
        {
            var html = Encoding.UTF8.GetBytes("<html><body><script>alert(document.cookie)</script></body></html>");

            Assert.False(new ImageValidation().IsValidExtension(File("picture.jpg", html)));
        }

        [Fact]
        public void An_executable_renamed_as_an_image_is_refused()
        {
            var executable = new byte[] { 0x4D, 0x5A, 0x90, 0x00 }; // "MZ"

            Assert.False(new ImageValidation().IsValidExtension(File("picture.png", executable)));
        }

        [Fact]
        public void A_jpeg_declared_as_a_png_is_refused()
        {
            Assert.False(new ImageValidation().IsValidExtension(File("photo.png", JpegHeader)));
        }

        // ---- Genuine files are still accepted -----------------------------------------

        [Theory]
        [InlineData("photo.png")]
        [InlineData("photo.PNG")]
        public void A_real_png_is_accepted(string name)
        {
            Assert.True(new ImageValidation().IsValidExtension(File(name, PngHeader)));
        }

        [Theory]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        public void A_real_jpeg_is_accepted(string name)
        {
            Assert.True(new ImageValidation().IsValidExtension(File(name, JpegHeader)));
        }

        [Fact]
        public void A_real_gif_is_accepted()
        {
            Assert.True(new ImageValidation().IsValidExtension(File("animation.gif", GifHeader)));
        }

        [Fact]
        public void A_real_pdf_is_accepted()
        {
            Assert.True(new ImageValidation().IsValidExtension(File("report.pdf", PdfHeader)));
        }

        [Fact]
        public void A_real_docx_is_accepted()
        {
            Assert.True(new ImageValidation().IsValidExtension(File("notes.docx", ZipHeader)));
        }

        // ---- Behaviour deliberately carried over unchanged -----------------------------

        [Theory]
        [InlineData("archive.zip")]
        [InlineData("archive.rar")]
        [InlineData("clip.mp4")]
        [InlineData("clip.mkv")]
        public void Archives_and_video_remain_refused(string name)
        {
            // The previous implementation classified these and then returned false. Keeping
            // that: this change does not widen what the CMS accepts.
            Assert.False(new ImageValidation().IsValidExtension(File(name, ZipHeader)));
        }

        // ---- Size, and malformed input -------------------------------------------------

        [Fact]
        public void An_oversized_image_is_refused()
        {
            var tooBig = File("huge.png", PngHeader, (int)ImageValidation.MaxImageBytes + 1);

            Assert.False(new ImageValidation().IsValidExtension(tooBig));
        }

        [Fact]
        public void An_empty_file_is_refused()
        {
            var empty = new FormFile(new MemoryStream(Array.Empty<byte>()), 0, 0, "file", "empty.png")
            {
                Headers = new HeaderDictionary(),
            };

            Assert.False(new ImageValidation().IsValidExtension(empty));
        }

        [Theory]
        [InlineData("noextension")]
        [InlineData("")]
        [InlineData(".")]
        public void A_file_without_a_usable_extension_is_refused(string name)
        {
            Assert.False(new ImageValidation().IsValidExtension(File(name, PngHeader)));
        }

        [Fact]
        public void A_double_extension_is_judged_on_the_final_one()
        {
            // "shell.php.png" is a png as far as the web server is concerned; "shell.png.php"
            // is not, and is refused.
            Assert.True(new ImageValidation().IsValidExtension(File("shell.php.png", PngHeader)));
            Assert.False(new ImageValidation().IsValidExtension(File("shell.png.php", PngHeader)));
        }

        // ---- Stored names ---------------------------------------------------------------

        [Fact]
        public void Generated_names_do_not_collide()
        {
            var validation = new ImageValidation();
            var file = File("photo.png", PngHeader);

            var names = Enumerable.Range(0, 200)
                .Select(_ => validation.GetNewFileName("banner", file))
                .ToList();

            Assert.Equal(names.Count, names.Distinct().Count());
        }

        [Fact]
        public void Generated_names_keep_the_extension_and_carry_no_path()
        {
            var name = new ImageValidation().GetNewFileName("banner", File("photo.png", PngHeader));

            Assert.EndsWith(".png", name);
            Assert.DoesNotContain('/', name);
            Assert.DoesNotContain('\\', name);
            Assert.DoesNotContain("..", name);
        }

        [Fact]
        public void A_hostile_prefix_cannot_introduce_a_path()
        {
            var name = new ImageValidation().GetNewFileName("../../evil", File("photo.png", PngHeader));

            Assert.DoesNotContain("..", name);
            Assert.DoesNotContain('/', name);
            Assert.DoesNotContain('\\', name);
        }

        // ---- Path containment ------------------------------------------------------------

        [Fact]
        public void An_upload_location_inside_the_root_resolves()
        {
            var root = Path.GetTempPath();

            var resolved = ImageValidation.ResolveWithin(root, "\\media\\banner\\");

            Assert.NotNull(resolved);
            Assert.StartsWith(Path.GetFullPath(root), resolved, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("\\..\\..\\Windows\\System32")]
        [InlineData("..\\..\\..\\")]
        [InlineData("\\media\\..\\..\\..\\elsewhere")]
        public void An_upload_location_that_escapes_the_root_is_refused(string hostile)
        {
            Assert.Null(ImageValidation.ResolveWithin(Path.Combine(Path.GetTempPath(), "wwwroot"), hostile));
        }
    }
}
