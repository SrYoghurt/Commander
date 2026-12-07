using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Scripting;

namespace GodotClient.Services;

/// <summary>
/// Carga el catálogo local de cartas, valida archivos .txt de mazos y obtiene texturas en caché.
/// </summary>
public sealed class DeckCatalogService
{
    private readonly LocalDataPaths _paths;
    private readonly DeckTxtParser _parser = new();
    private readonly Dictionary<string, ImageTexture?> _textureCache = new(StringComparer.OrdinalIgnoreCase);
    private CardCatalog _catalog = new([]);

    public DeckCatalogService(LocalDataPaths paths)
    {
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }

    public int CatalogCount => _catalog.Count;
    public string DecksDirectory => _paths.DecksDirectory;
    public CardCatalog Catalog => _catalog;

    public DeckList ParseDeckFile(string deckFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deckFileName);
        var filePath = Path.Combine(_paths.DecksDirectory, deckFileName);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"No se encontró el mazo '{deckFileName}'.", filePath);
        }

        return _parser.Parse(File.ReadAllText(filePath), deckFileName);
    }

    /// <summary>
    /// Carga cards_pool.json desde Data/cache/.
    /// </summary>
    public async Task<int> LoadCatalogAsync()
    {
        var cards = await CardsPoolSerializer.LoadAsync(_paths.CardsPoolPath);
        _catalog = new CardCatalog(cards);
        var scripts = await CardScriptsSerializer.LoadAsync(_paths.CardScriptsPath);
        if (scripts.Count > 0) CompiledScriptRegistry.Load(scripts);
        return _catalog.Count;
    }

    /// <summary>
    /// Lista los nombres de archivo .txt disponibles en Data/decks/.
    /// </summary>
    public IReadOnlyList<string> GetAvailableDeckFiles()
    {
        if (!Directory.Exists(_paths.DecksDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(_paths.DecksDirectory, "*.txt", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// Parsea y valida un archivo de mazo respecto al catálogo e imágenes en caché.
    /// </summary>
    public DeckValidationResult ValidateDeckFile(string deckFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deckFileName);

        var filePath = Path.Combine(_paths.DecksDirectory, deckFileName);
        if (!File.Exists(filePath))
        {
            return new DeckValidationResult(deckFileName, [], 0, [], [], [$"No existe {deckFileName}"]);
        }

        var content = File.ReadAllText(filePath);
        var deck = _parser.Parse(content, deckFileName);
        var validator = new DeckValidator(_catalog, _paths.CacheDirectory);
        return validator.Validate(deck);
    }

    /// <summary>
    /// Carga una textura de carta desde Data/cache/ o devuelve null si falta el archivo.
    /// </summary>
    public ImageTexture? LoadCardTexture(string relativeImagePath)
    {
        if (string.IsNullOrWhiteSpace(relativeImagePath))
        {
            return null;
        }

        if (_textureCache.TryGetValue(relativeImagePath, out var cached))
        {
            return cached;
        }

        var fullPath = _paths.ResolveCacheImagePath(relativeImagePath);
        if (!File.Exists(fullPath))
        {
            var fallback = relativeImagePath.StartsWith("images/tokens/", StringComparison.OrdinalIgnoreCase)
                ? TokenTextureFallback.Create(relativeImagePath)
                : null;
            _textureCache[relativeImagePath] = fallback;
            return fallback;
        }

        var image = Image.LoadFromFile(fullPath);
        if (image is not null && !image.HasMipmaps() && image.GetWidth() > 0 && image.GetHeight() > 0)
        {
            image.GenerateMipmaps();
        }

        var texture = image is null ? null : ImageTexture.CreateFromImage(image);
        _textureCache[relativeImagePath] = texture;
        return texture;
    }
}
