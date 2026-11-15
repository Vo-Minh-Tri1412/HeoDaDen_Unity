using System;
using System.IO;
using UnityEngine;

namespace MochiGrove.World.Editor
{
    [CreateAssetMenu(menuName = "MochiGrove/World/Import Settings")]
    public sealed class WorldImportSettings : ScriptableObject
    {
        [SerializeField] private string revision = "v004";
        [SerializeField] private string sourceDirectory = "SourceArt/WorldIsland/v004";
        [SerializeField] private string cacheDirectory = "Library/WorldIslandSource/v004";
        [SerializeField] private string generatedDirectory = "Assets/MochiGrove/World/Generated/v004";
        [SerializeField] private string pythonExecutable = "python";
        [SerializeField] private int alphamapResolution = 512;
        [SerializeField] private int proxyResolution = 129;
        [SerializeField] private int proxyTextureResolution = 256;
        [SerializeField, Min(1)] private float proxySkirtDepth = 100;

        public string Revision => revision;
        public string SourceDirectory => sourceDirectory;
        public string CacheDirectory => cacheDirectory;
        public string GeneratedDirectory => generatedDirectory;
        public string PythonExecutable => pythonExecutable;
        public int AlphamapResolution => alphamapResolution;
        public int ProxyResolution => proxyResolution;
        public int ProxyTextureResolution => proxyTextureResolution;
        public float ProxySkirtDepth => proxySkirtDepth;
        public string ReceiptPath => "Docs/WorldIsland/Receipts/" + revision + ".json";
        public string AuthoringDirectory => "Assets/MochiGrove/World/Authoring/" + revision;

        public void Validate()
        {
            string root = Path.GetFullPath(Application.dataPath + "/..");
            string generated = Path.GetFullPath(generatedDirectory);
            string allowed = Path.GetFullPath("Assets/MochiGrove/World/Generated") + Path.DirectorySeparatorChar;
            if (string.IsNullOrWhiteSpace(revision) || revision.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                !generated.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(Path.Combine(root, sourceDirectory, "provenance.json")) ||
                string.IsNullOrWhiteSpace(pythonExecutable) || alphamapResolution < 16 ||
                (alphamapResolution & (alphamapResolution - 1)) != 0 ||
                proxyResolution < 3 || 512 % (proxyResolution - 1) != 0 || proxyTextureResolution < 16 || proxySkirtDepth <= 0)
                throw new InvalidOperationException("Invalid import paths, source provenance or raster settings.");
        }
    }
}
