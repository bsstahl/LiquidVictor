using System;
using System.Collections.Generic;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Interfaces;

public interface ICommandEngine
{
    string GetHelp();
    string BuildPresentation(Guid slideDeckId, string presentationPath);
    string BuildPresentation(Guid slideDeckId, string presentationPath, Format? format, IEnumerable<string> flags)
        => format is null && (flags is null || !System.Linq.Enumerable.Any(flags))
            ? this.BuildPresentation(slideDeckId, presentationPath)
            : throw new NotSupportedException("This command engine does not support format- or flag-based slide selection.");
    string BuildPresentation(Guid slideDeckId, string presentationPath, Format? format, IEnumerable<string> flags, Uri? slideDeckUrl)
        => slideDeckUrl is null
            ? this.BuildPresentation(slideDeckId, presentationPath, format, flags)
            : throw new NotSupportedException("This command engine does not support SlideDeckUrl overrides.");
    string CreateTableOfContents(Guid slideDeckId, string outputFilePath);
}
