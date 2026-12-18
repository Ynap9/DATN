using PdfSharp.Fonts;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using System.Collections.Concurrent;

namespace kho.be.infrastructure.external.DigitalSignature.Base
{
    public class AppearanceFontResolver : IFontResolver
    {
        private static readonly EnumerationOptions FileSearchOptions = new()
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MatchCasing = MatchCasing.CaseInsensitive,
        };

        private readonly ConcurrentDictionary<string, string?> _pathByFamily = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, byte[]> _bytesByPath = new();

        public bool HasFont(string familyName)
        {
            return FindPath(familyName) != null;
        }

        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic)
        {
            if ((bold || italic) && FindStyledPath(familyName, bold, italic) is { } styledPath)
            {
                return new FontResolverInfo(styledPath);
            }
            var path = FindPath(familyName)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorAppearanceBuildFailed, string.Format(PdfSigningConst.FONT_MISSING_MESSAGE, familyName));
            return new FontResolverInfo(path, bold, italic);
        }

        public byte[]? GetFont(string faceName)
        {
            return _bytesByPath.GetOrAdd(faceName, File.ReadAllBytes);
        }

        private string? FindPath(string familyName)
        {
            return _pathByFamily.GetOrAdd(familyName, family => Locate(PdfSigningConst.FONT_FILES.TryGetValue(family, out var files) ? files : PdfSigningConst.SERIF_REGULAR_FILES));
        }

        private string? FindStyledPath(string familyName, bool bold, bool italic)
        {
            return _pathByFamily.GetOrAdd($"{familyName}|{bold}|{italic}", _ =>
                PdfSigningConst.STYLED_FONT_FILES.TryGetValue(familyName, out var styles) && styles.TryGetValue((bold, italic), out var files)
                    ? Locate(files)
                    : null);
        }

        private static string? Locate(IReadOnlyList<string> fileNames)
        {
            var directories = new[] { Environment.GetFolderPath(Environment.SpecialFolder.Fonts) }
                .Concat(PdfSigningConst.FONT_SEARCH_DIRECTORIES)
                .Where(directory => !string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory));
            foreach (var directory in directories)
            {
                foreach (var fileName in fileNames)
                {
                    var found = Directory.EnumerateFiles(directory, fileName, FileSearchOptions).FirstOrDefault();
                    if (found != null)
                    {
                        return found;
                    }
                }
            }
            return null;
        }
    }
}
