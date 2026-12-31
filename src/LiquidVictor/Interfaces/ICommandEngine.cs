using System;
using System.Collections.Generic;
using LiquidVictor.Enumerations;

namespace LiquidVictor.Interfaces;

public interface ICommandEngine
{
    string GetHelp();
    string BuildPresentation(Guid slideDeckId, string presentationPath);
    string BuildPresentation(Guid slideDeckId, string presentationPath, Format? format, IEnumerable<string> flags)
        => this.BuildPresentation(slideDeckId, presentationPath);
    string CreateTableOfContents(Guid slideDeckId, string outputFilePath);
}
