using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Emby.Books
{
    internal static class BookAuthors
    {
        private const long MaxXmlBytes = 2 * 1024 * 1024;
        private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
        private static readonly XNamespace Opf = "http://www.idpf.org/2007/opf";
        private static readonly string[] BookExtensions = { ".epub", ".pdf", ".mobi", ".azw", ".azw3", ".fb2", ".cbz", ".cbr", ".djvu", ".txt" };

        public static string[] Read(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return Array.Empty<string>();

            // A same-basename sidecar is unambiguous. Calibre uses metadata.opf
            // inside a dedicated book folder, which can contain several formats.
            var sidecar = Path.ChangeExtension(path, ".opf");
            if (File.Exists(sidecar))
            {
                var authors = TryReadOpf(sidecar);
                if (authors.Length != 0) return authors;
            }

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                var calibre = Path.Combine(directory, "metadata.opf");
                if (File.Exists(calibre) && IsSingleBookFolder(directory, path))
                {
                    var authors = TryReadOpf(calibre);
                    if (authors.Length != 0) return authors;
                }
            }

            if (!string.Equals(Path.GetExtension(path), ".epub", StringComparison.OrdinalIgnoreCase))
                return Array.Empty<string>();

            using (var file = File.OpenRead(path))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read))
            {
                var container = archive.GetEntry("META-INF/container.xml");
                if (container == null || container.Length > MaxXmlBytes)
                    return Array.Empty<string>();
                XDocument document;
                using (var stream = container.Open()) document = LoadXml(stream);
                var package = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "rootfile"
                    && (string)e.Attribute("media-type") == "application/oebps-package+xml");
                var packagePath = (string)package?.Attribute("full-path");
                if (string.IsNullOrWhiteSpace(packagePath)) return Array.Empty<string>();
                // Read the entry directly; never extract to disk.
                var entry = archive.GetEntry(packagePath);
                if (entry == null || entry.Length > MaxXmlBytes) return Array.Empty<string>();
                using (var stream = entry.Open()) return Parse(LoadXml(stream));
            }
        }

        private static bool IsSingleBookFolder(string directory, string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            return Directory.EnumerateFiles(directory)
                .Where(p => BookExtensions.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
                .All(p => string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.OrdinalIgnoreCase));
        }

        private static string[] TryReadOpf(string path)
        {
            try
            {
                if (new FileInfo(path).Length > MaxXmlBytes) return Array.Empty<string>();
                using (var stream = File.OpenRead(path)) return Parse(LoadXml(stream));
            }
            catch (XmlException) { return Array.Empty<string>(); }
            catch (IOException) { return Array.Empty<string>(); }
            catch (UnauthorizedAccessException) { return Array.Empty<string>(); }
        }

        private static XDocument LoadXml(Stream stream)
        {
            using (var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxXmlBytes
            }))
                return XDocument.Load(reader);
        }

        private static string[] Parse(XDocument document)
        {
            var metadata = document.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");
            if (metadata == null) return Array.Empty<string>();
            var names = new List<string>();
            foreach (var creator in metadata.Elements(Dc + "creator"))
            {
                var roles = new List<string>();
                var role = (string)creator.Attribute(Opf + "role") ?? (string)creator.Attribute("role");
                if (!string.IsNullOrWhiteSpace(role)) roles.Add(role);
                var id = (string)creator.Attribute("id");
                if (!string.IsNullOrWhiteSpace(id))
                    roles.AddRange(metadata.Elements().Where(e => e.Name.LocalName == "meta"
                        && (string)e.Attribute("refines") == "#" + id
                        && (string)e.Attribute("property") == "role").Select(e => e.Value));
                // Untyped dc:creator is an author for conventional ebook metadata.
                // Exclude explicitly typed editors, illustrators and translators.
                if (roles.Count != 0 && !roles.Any(r => string.Equals(r.Trim(), "aut", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(r.Trim(), "author", StringComparison.OrdinalIgnoreCase))) continue;
                var name = creator.Value.Trim();
                if (name.Length > 0 && name.Length <= 300) names.Add(name);
            }
            return names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }
}
