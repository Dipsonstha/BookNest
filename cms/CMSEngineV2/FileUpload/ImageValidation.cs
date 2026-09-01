using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CMSEngineV2.Controllers
{
    /// <summary>
    /// Validates uploaded files and names them for storage.
    /// </summary>
    /// <remarks>
    /// <para><b>Audit E-09.</b> Validation used to be the file's extension alone, taken from
    /// the client-supplied name, and the image allowlist included <c>svg</c>. Uploads land
    /// under <c>wwwroot</c> and are served from the site's own origin, so both mattered:</para>
    /// <list type="bullet">
    /// <item>An SVG is XML. It can carry <c>&lt;script&gt;</c> and event handlers, so opening
    /// an uploaded one executes attacker script in the site's origin - stored XSS against
    /// every administrator who views the media library.</item>
    /// <item>Because only the extension was checked, any payload renamed <c>.png</c> was
    /// accepted and written verbatim. Content sniffing can then get it executed or rendered
    /// as something other than an image.</item>
    /// <item>There was no size limit, so one request could fill the disk.</item>
    /// <item>Stored names were built from <c>DateTime.Now.ToString()</c> - culture-dependent -
    /// plus <c>Random.Next(0, 100)</c>, which collides readily and silently overwrites.</item>
    /// </list>
    /// <para>Now: SVG is refused, the declared extension must match the file's actual
    /// signature, size is capped, and stored names are generated rather than derived from
    /// anything the client sent.</para>
    /// </remarks>
    public class ImageValidation
    {
        internal const long MaxImageBytes = 10L * 1024 * 1024;
        internal const long MaxDocumentBytes = 25L * 1024 * 1024;

        // SVG is deliberately absent. It is an executable document, not an image.
        private static readonly string[] ImageTypes = { "png", "jpg", "jpeg", "gif", "webp" };
        private static readonly string[] DocumentTypes = { "doc", "docx", "xls", "xlsx", "pdf", "ppt", "pptx" };

        /// <summary>
        /// True when the file may be stored: the extension is allowed, the content matches
        /// that extension, and the size is within the limit for its kind.
        /// </summary>
        internal bool IsValidExtension(IFormFile filename)
        {
            if (filename == null || filename.Length <= 0)
            {
                return false;
            }

            string extension = GetExtension(filename.FileName);
            if (string.IsNullOrEmpty(extension))
            {
                return false;
            }

            bool isImage = ImageTypes.Contains(extension);
            bool isDocument = DocumentTypes.Contains(extension);

            if (!isImage && !isDocument)
            {
                // Archives and video were rejected by the previous implementation too, via a
                // switch that classified them and then returned false. Behaviour unchanged.
                return false;
            }

            if (filename.Length > (isImage ? MaxImageBytes : MaxDocumentBytes))
            {
                return false;
            }

            return HasMatchingSignature(filename, extension);
        }

        /// <summary>
        /// The name a validated file is stored under. Generated, not derived from the
        /// client-supplied name, so it cannot influence the path and cannot collide.
        /// </summary>
        internal string GetNewFileName(string filenamestart, IFormFile filename)
        {
            string prefix = Sanitise(filenamestart);
            string extension = GetExtension(filename?.FileName);

            if (string.IsNullOrEmpty(extension))
            {
                throw new InvalidOperationException(
                    "GetNewFileName was called for a file with no usable extension. " +
                    "Call IsValidExtension first.");
            }

            // Invariant timestamp for readability, GUID for uniqueness.
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            string unique = Guid.NewGuid().ToString("N").Substring(0, 12);

            return string.IsNullOrEmpty(prefix)
                ? $"{stamp}_{unique}.{extension}"
                : $"{prefix}_{stamp}_{unique}.{extension}";
        }

        /// <summary>
        /// Resolves <paramref name="relativePath"/> under <paramref name="root"/> and returns
        /// null if the result escapes it.
        /// </summary>
        /// <remarks>
        /// <c>UploadFilesWihtLocation</c> takes its destination from a form field, so without
        /// this a caller could supply a path containing <c>..</c> and write outside wwwroot.
        /// </remarks>
        internal static string ResolveWithin(string root, string relativePath)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                return null;
            }

            string rootFull = Path.GetFullPath(root)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            string combined;
            try
            {
                combined = Path.GetFullPath(Path.Combine(rootFull, (relativePath ?? string.Empty).TrimStart('\\', '/')));
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                return null;
            }
            catch (PathTooLongException)
            {
                return null;
            }

            bool inside = combined.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    combined.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                    rootFull,
                    StringComparison.OrdinalIgnoreCase);

            return inside ? combined : null;
        }

        private static string GetExtension(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            // Path.GetExtension over Split('.').Last(): it ignores any directory component a
            // client may have put in the name, and returns empty rather than the whole name
            // when there is no dot at all.
            string extension = Path.GetExtension(fileName);
            if (string.IsNullOrEmpty(extension) || extension.Length < 2)
            {
                return null;
            }

            return extension.Substring(1).ToLowerInvariant();
        }

        private static string Sanitise(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var kept = value
                .Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
                .ToArray();

            return new string(kept);
        }

        private static bool HasMatchingSignature(IFormFile file, string extension)
        {
            byte[] header = new byte[8];
            int read;

            try
            {
                using (var stream = file.OpenReadStream())
                {
                    read = stream.Read(header, 0, header.Length);
                }
            }
            catch (IOException)
            {
                return false;
            }

            if (read < 4)
            {
                return false;
            }

            switch (extension)
            {
                case "png":
                    return Matches(header, read, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);

                case "jpg":
                case "jpeg":
                    return Matches(header, read, 0xFF, 0xD8, 0xFF);

                case "gif":
                    return Matches(header, read, 0x47, 0x49, 0x46, 0x38); // "GIF8"

                case "webp":
                    return Matches(header, read, 0x52, 0x49, 0x46, 0x46); // "RIFF"

                case "pdf":
                    return Matches(header, read, 0x25, 0x50, 0x44, 0x46); // "%PDF"

                case "docx":
                case "xlsx":
                case "pptx":
                    return Matches(header, read, 0x50, 0x4B); // ZIP container

                case "doc":
                case "xls":
                case "ppt":
                    return Matches(header, read, 0xD0, 0xCF, 0x11, 0xE0); // OLE2 compound file

                default:
                    return false;
            }
        }

        private static bool Matches(byte[] header, int read, params int[] signature)
        {
            if (read < signature.Length)
            {
                return false;
            }

            for (int i = 0; i < signature.Length; i++)
            {
                if (header[i] != (byte)signature[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
