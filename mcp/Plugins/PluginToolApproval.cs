using System.Security.Cryptography;
using System.Text;

namespace GeoPreviewer.Plugins;

internal sealed class PluginToolApproval(PluginStore store)
{
    internal readonly string DirectoryPath = Path.Combine(
        Environment.GetEnvironmentVariable("GEOPREVIEWER_LOCAL_STATE_ROOT")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeoPreviewer"),
        "mcp-approvals", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(store.Root))));

    internal string Approval(string id) => Path.Combine(DirectoryPath, PluginPackage.CheckId(id) + ".digest");

    public void Approve(string id, string digest)
    {
        var package = store.Discover().Active.SingleOrDefault(p => p.Manifest.Id == id);
        PluginPackage.Require(package?.Manifest.McpTools != null && package.Digest == digest,
            "Enable the exact plugin first, then approve its MCP tools with the current digest");
        Directory.CreateDirectory(DirectoryPath);
        var file = Approval(id);
        var temp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, digest);
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
    }

    public void Revoke(string id)
    {
        var file = Approval(id);
        if (File.Exists(file)) File.Delete(file);
    }
}
