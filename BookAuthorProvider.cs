using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Logging;

namespace Emby.Books
{
    public sealed class BookAuthorProvider : ICustomMetadataProvider<Book>
    {
        private readonly ILibraryManager library;
        private readonly ILogger logger;

        public BookAuthorProvider(ILibraryManager library, ILogManager logManager)
        {
            this.library = library;
            logger = logManager.GetLogger("Books");
        }

        public string Name => "Books";

        public Task<ItemUpdateType> FetchAsync(MetadataResult<Book> result, MetadataRefreshOptions options,
            LibraryOptions libraryOptions, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var book = result.Item;
            if (book == null || book.IsLocked || (book.LockedFields != null && book.LockedFields.Contains(MetadataFields.Cast)))
                return Task.FromResult(ItemUpdateType.None);

            try
            {
                var authors = BookAuthors.Read(book.Path);
                if (authors.Length == 0) return Task.FromResult(ItemUpdateType.None);

                // Preserve both current provider results and already saved credits.
                var stored = library.GetItemPeople(book) ?? new List<PersonInfo>();
                var people = result.People == null ? stored : new List<PersonInfo>(result.People);
                foreach (var p in stored)
                    if (!people.Any(q => q.Type == p.Type && string.Equals(q.Name, p.Name, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(q.Role, p.Role, StringComparison.OrdinalIgnoreCase)))
                        people.Add(p);

                // Do not replace existing writer credits.
                if (people.Any(p => p.Type == PersonType.Writer)) return Task.FromResult(ItemUpdateType.None);
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var name in authors)
                    people.Add(new PersonInfo { Name = name, Type = PersonType.Writer, Role = "Author" });

                result.People = people;
                logger.Info("Books: submitted {0} author credit(s) for {1}; SupportsPeople={2}",
                    authors.Length, book.Name, book.SupportsPeople);
                return Task.FromResult(ItemUpdateType.MetadataImport);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is XmlException)
            {
                logger.Warn("Books: cannot read author metadata for {0}: {1}", book.Name, ex.Message);
                return Task.FromResult(ItemUpdateType.None);
            }
        }
    }
}
