namespace FreeAgent.Client.Samples.Shared.Turpinverse;

/// <summary>
/// Loads a JSON array canon file into memory.
/// </summary>
public class TurpinverseJsonArrayCatalog<T> : IDisposable where T : class
{
    private readonly TurpinverseCanonClient _canonClient;
    private readonly string _fileName;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private IReadOnlyList<T>? _items;

    public TurpinverseJsonArrayCatalog(TurpinverseCanonClient canonClient, string fileName)
    {
        _canonClient = canonClient ?? throw new ArgumentNullException(nameof(canonClient));
        _fileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
    }

    public async Task EnsureLoadedAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        if (!forceRefresh && _items is not null)
        {
            return;
        }

        await _loadLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!forceRefresh && _items is not null)
            {
                return;
            }

            if (forceRefresh)
            {
                _canonClient.ClearCache();
                _items = null;
            }

            _items = await _canonClient.LoadJsonAsync<T[]>(_fileName, cancellationToken).ConfigureAwait(false) ?? [];
        }
        finally
        {
            _loadLock.Release();
        }
    }

    public IReadOnlyList<T> Items
    {
        get
        {
            if (_items is null)
            {
                throw new InvalidOperationException(
                    $"Call EnsureLoadedAsync before accessing Turpinverse canon file '{_fileName}'.");
            }

            return _items;
        }
    }

    public void InvalidateInMemory() => _items = null;

    public void Dispose()
    {
        _loadLock.Dispose();
        GC.SuppressFinalize(this);
    }
}
