# Emby Books

Experimental native author credits for Emby Server 4.10.3.0. Uses the same SDK as the Wikidata plugin (4.10.0.24-beta2), with no dependency on that plugin.

## Install

Download [Emby.Books.dll](https://github.com/Astrotomic/emby-plugin-books/releases/latest/download/Emby.Books.dll) from the latest GitHub release. On Linux, download first, stop Emby, replace the DLL and start Emby again:

```bash
tmp=$(mktemp) && wget -q https://github.com/Astrotomic/emby-plugin-books/releases/latest/download/Emby.Books.dll -O "$tmp" && sudo systemctl stop emby-server && sudo install -o emby -g emby -m 644 "$tmp" /var/lib/emby/plugins/Emby.Books.dll && sudo systemctl start emby-server && rm -f "$tmp"
```

## Experiment

After restart, check Books in the plugin list and the book library's metadata settings (enable it if listed). Refresh one book with embedded EPUB metadata or a Calibre OPF sidecar. Do not refresh the entire library until you have verified behavior on one book.

The provider reads a same-basename OPF sidecar, Calibre's metadata.opf in a single-book folder, or the EPUB package metadata. Other formats require a sidecar. It submits native Writer credits with role Author, respecting locked metadata and leaving existing writers alone. It never writes ebook files, contacts remote providers, guesses authors from filenames, or creates fake media.

Check the server log for `Books: submitted ... SupportsPeople=...`, inspect the book's People data and query the person with Book included. Whether Emby persists these credits, exposes the reverse relationship and renders either direction across clients is the point of this experimental release, not a confirmed feature.

## Build and release

```bash
dotnet build Emby.Books.csproj -c Release
```

Pushes and pull requests build in CI. Successful builds on main publish the version in the project file as a GitHub Release with the DLL attached. An existing version is not overwritten.
