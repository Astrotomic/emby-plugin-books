using System;
using MediaBrowser.Common.Plugins;

namespace Emby.Books
{
    public sealed class Plugin : BasePlugin
    {
        public override Guid Id => new Guid("e68c069c-69b2-4c7f-b8ba-becc560ca6f1");
        public override string Name => "Books";
        public override string Description => "Import local ebook authors as native person credits.";
    }
}
