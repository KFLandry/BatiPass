using BatiPass.Shared;

namespace BatiPass.ApiService;

public sealed class DocumentStorage
{
    public DocumentStorage(IConfiguration configuration)
    {
        var rootPath = configuration["DocumentStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            var localApplicationData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData
            );
            if (string.IsNullOrWhiteSpace(localApplicationData))
                throw new InvalidOperationException(
                    "Configure DocumentStorage:RootPath when local application data is unavailable."
                );

            rootPath = Path.Combine(localApplicationData, "BatiPass", "documents");
        }

        RootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public async Task EnregistrerAsync(string cle, Stream source, CancellationToken ct)
    {
        var path = Chemin(cle);
        var cree = false;
        var termine = false;
        try
        {
            await using var destination = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan
            );
            cree = true;
            var buffer = new byte[81920];
            long total = 0;
            int lus;
            while ((lus = await source.ReadAsync(buffer, ct)) > 0)
            {
                total += lus;
                if (total > LimitesDocument.TailleMaximaleFichier)
                    throw new InvalidDataException("Le PDF dépasse la taille maximale autorisée.");
                await destination.WriteAsync(buffer.AsMemory(0, lus), ct);
            }

            termine = true;
        }
        finally
        {
            if (!termine && cree && File.Exists(path))
                File.Delete(path);
        }
    }

    public FileStream Ouvrir(string cle) =>
        new(Chemin(cle), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

    public bool Existe(string cle) => File.Exists(Chemin(cle));

    public void Supprimer(string cle)
    {
        var path = Chemin(cle);
        if (File.Exists(path))
            File.Delete(path);
    }

    private string Chemin(string cle)
    {
        if (!Guid.TryParseExact(cle, "N", out _))
            throw new InvalidOperationException("Clé de stockage de document invalide.");
        return Path.Combine(RootPath, $"{cle}.pdf");
    }
}
