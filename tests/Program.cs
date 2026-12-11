using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Emby.Books;

var root = Path.Combine(Path.GetTempPath(), "emby-books-tests-" + Guid.NewGuid());
Directory.CreateDirectory(root);
try
{
    var epub = Path.Combine(root, "Example.epub");
    var opf = @"<package xmlns=""http://www.idpf.org/2007/opf"" xmlns:dc=""http://purl.org/dc/elements/1.1/""><metadata>
        <dc:creator id=""a"">Example Author</dc:creator>
        <meta refines=""#a"" property=""role"">aut</meta>
        <dc:creator id=""b"">Example Editor</dc:creator>
        <meta refines=""#b"" property=""role"">edt</meta>
        <dc:creator opf:role=""aut"" xmlns:opf=""http://www.idpf.org/2007/opf"">Second Author</dc:creator>
        <dc:creator>Example Author</dc:creator>
        </metadata></package>";
    using (var zip = ZipFile.Open(epub, ZipArchiveMode.Create))
    {
        Write(zip, "META-INF/container.xml", @"<container xmlns=""urn:oasis:names:tc:opendocument:xmlns:container""><rootfiles><rootfile full-path=""OPS/book.opf"" media-type=""application/oebps-package+xml""/></rootfiles></container>");
        Write(zip, "OPS/book.opf", opf);
    }

    Assert(BookAuthors.Read(epub), "Example Author", "Second Author");
    var pdf = Path.Combine(root, "Example.pdf");
    File.WriteAllText(pdf, "");
    File.WriteAllText(Path.Combine(root, "metadata.opf"), opf);
    Assert(BookAuthors.Read(pdf), "Example Author", "Second Author");
    var unrelated = Path.Combine(root, "Unrelated.pdf");
    File.WriteAllText(unrelated, "");
    Assert(BookAuthors.Read(unrelated));
    File.WriteAllText(Path.ChangeExtension(unrelated, ".opf"), opf);
    Assert(BookAuthors.Read(unrelated), "Example Author", "Second Author");
    File.WriteAllText(Path.ChangeExtension(unrelated, ".opf"), @"<!DOCTYPE package [<!ENTITY x SYSTEM ""file:///etc/passwd"">]><package xmlns:dc=""http://purl.org/dc/elements/1.1/""><metadata><dc:creator>&x;</dc:creator></metadata></package>");
    Assert(BookAuthors.Read(unrelated));
    Console.WriteLine("All author metadata tests passed.");
}
finally { Directory.Delete(root, true); }

static void Write(ZipArchive zip, string name, string content)
{
    using var writer = new StreamWriter(zip.CreateEntry(name).Open());
    writer.Write(content);
}

static void Assert(string[] actual, params string[] expected)
{
    if (!actual.SequenceEqual(expected))
        throw new Exception($"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");
}
