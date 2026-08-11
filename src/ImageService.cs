using System.IO;
using System.Windows.Media.Imaging;

namespace Nfgss;

/// <summary>
/// Builds and serves the pool of usable image files. Each saver window holds
/// its own instance so monitors advance independently and randomly.
/// </summary>
public sealed class ImageService
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp",
    };

    private readonly Settings _settings;
    private readonly Random _rng;
    private readonly List<string> _pool;

    // Files already proven too small (or unreadable); never retried this session.
    private readonly HashSet<string> _rejected = new(StringComparer.OrdinalIgnoreCase);

    private string? _last;

    public ImageService(Settings settings, IReadOnlyList<string> pool, Random? rng = null)
    {
        _settings = settings;
        _rng = rng ?? Random.Shared;
        _pool = new List<string>(pool);
    }

    public bool HasImages => _pool.Count > 0;

    /// <summary>Enumerates all usable image files once so it can be shared across monitors.</summary>
    public static List<string> BuildPool(Settings settings)
    {
        var files = new List<string>();
        var option = settings.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var folder in settings.Folders)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*", option))
                {
                    if (Extensions.Contains(Path.GetExtension(file)))
                        files.Add(file);
                }
            }
            catch
            {
                // Skip folders we can't enumerate (permissions, unplugged drives, ...).
            }
        }
        return files;
    }

    /// <summary>
    /// Picks a random image that meets the minimum-size bar, avoiding an
    /// immediate repeat. Returns null only if the pool is exhausted.
    /// </summary>
    public BitmapImage? Next(int decodePixelWidth)
    {
        // Bounded attempts so a folder full of tiny images can't spin forever.
        int budget = Math.Min(_pool.Count * 2, 400);

        for (int i = 0; i < budget; i++)
        {
            if (_pool.Count == _rejected.Count)
                break;

            var candidate = _pool[_rng.Next(_pool.Count)];
            if (_rejected.Contains(candidate))
                continue;
            if (_pool.Count > 1 && candidate == _last)
                continue;

            if (!MeetsMinimumSize(candidate))
            {
                _rejected.Add(candidate);
                continue;
            }

            var bmp = TryLoad(candidate, decodePixelWidth);
            if (bmp == null)
            {
                _rejected.Add(candidate);
                continue;
            }

            _last = candidate;
            return bmp;
        }
        return null;
    }

    private bool MeetsMinimumSize(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            // Metadata-only read: dimensions without decoding pixels.
            var decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile,
                BitmapCacheOption.None);

            if (decoder.Frames.Count == 0)
                return false;

            var frame = decoder.Frames[0];
            return frame.PixelWidth >= _settings.MinWidth
                && frame.PixelHeight >= _settings.MinHeight;
        }
        catch
        {
            return false;
        }
    }

    private static BitmapImage? TryLoad(string path, int decodePixelWidth)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            // Decode down to roughly the target width to keep memory sane on big photos.
            if (decodePixelWidth > 0)
                bmp.DecodePixelWidth = decodePixelWidth;
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            bmp.Freeze(); // cross-thread safe + no further changes
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
